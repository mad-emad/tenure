using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceDays;

/// <summary>
/// <c>PUT /api/v1/attendance-days/{employeeId}/{date}</c>: an Admin replaces a person's punches of
/// one work date, with a reason (02-rules/attendance.md ATT-40, ATT-41). Punches that keep their
/// kind and time (to the minute, the form's precision) keep their exact instant and source; the others are removed or added with source
/// Admin. Never on the Admin's own record (AUTHZ-14).
/// </summary>
public static class EditAttendanceDay
{
    public const int ReasonMinLength = 5;
    public const int ReasonMaxLength = 500;
    public const int MaxPunches = 20;

    public sealed record PunchInput
    {
        [Required]
        public required PunchKind? Kind { get; init; }

        /// <summary>The local date of the punch; an overnight check-out is on the next date.</summary>
        [Required]
        public required DateOnly? Date { get; init; }

        [Required]
        public required TimeOnly? Time { get; init; }
    }

    public sealed record Request
    {
        [Required, MaxLength(MaxPunches)]
        public required IReadOnlyList<PunchInput> Punches { get; init; }

        [Required, StringLength(ReasonMaxLength, MinimumLength = ReasonMinLength)]
        public required string Reason
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{employeeId:guid}/{date}", Handle)
            .WithName(nameof(EditAttendanceDay))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<DayResponse>> Handle(
        Guid employeeId,
        DateOnly date,
        Request request,
        AppDbContext db,
        Access access,
        OrgClock clock,
        RowLocks locks,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await db.RequireAsync<Employee>(employeeId, ct);
        access.EnsureNotSelf(employeeId);
        if (date > clock.Today)
        {
            throw new DomainException(AttendanceErrors.PunchInFuture);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Employee>(employeeId, ct);

        var window = await AttendanceWrites.WindowAsync(db, employeeId, ct);
        var data = await AttendanceData.LoadAsync(
            db,
            window,
            date.AddDays(-1),
            date.AddDays(1),
            ct
        );
        var wanted = Validate(request, data, employeeId, date, clock);
        var (day, existing) = await AttendanceWrites.LoadDayAsync(db, employeeId, date, ct);
        if (Apply(db, clock, employeeId, date, wanted, day, existing) is { } change)
        {
            activity.Record(
                ActivityAction.Updated,
                change.Day,
                new ActivityDetails([change.Punches], request.Reason)
            );
            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);

        var fresh = await AttendanceData.LoadAsync(
            db,
            window,
            date.AddDays(-1),
            date.AddDays(1),
            ct
        );
        var current = fresh.Schedule(employeeId).WorkDate(clock.Now, clock.Zone);
        var result = fresh.Day(employeeId, date, current)!;
        return TypedResults.Ok(DayResponse.From(result, fresh.Punches(employeeId, date), clock));
    }

    // ATT-40: the resulting day satisfies ATT-02, ATT-05 and ATT-06, or nothing changes.
    private static List<(PunchKind Kind, DateTimeOffset At)> Validate(
        Request request,
        AttendanceData data,
        Guid employeeId,
        DateOnly date,
        OrgClock clock
    )
    {
        var schedule = data.Schedule(employeeId);
        var wanted = request
            .Punches.Select(p =>
                (Kind: p.Kind!.Value, At: clock.ToInstant(p.Date!.Value, p.Time!.Value))
            )
            .OrderBy(p => p.At)
            .ToList();
        var leave = wanted.Any(p => p.Kind == PunchKind.CheckIn)
            ? data.Leave(employeeId, date)
            : LeavePortion.None;
        AttendanceWrites.EnsureMayRecord(schedule, leave, date);
        foreach (var (_, at) in wanted)
        {
            if (at > clock.Now)
            {
                throw new DomainException(AttendanceErrors.PunchInFuture);
            }

            if (schedule.WorkDate(at, clock.Zone) != date)
            {
                throw new DomainException(AttendanceErrors.PunchOutsideWorkDate);
            }
        }

        if (!AttendanceRules.IsValidSequence([.. wanted.Select(p => new PunchFact(p.Kind, p.At))]))
        {
            throw new DomainException(AttendanceErrors.InvalidSequence);
        }

        return wanted;
    }

    // Kept punches keep their source; the rest are removed or added with source Admin. Null when
    // nothing changes.
    private static (AttendanceDay Day, FieldChange Punches)? Apply(
        AppDbContext db,
        OrgClock clock,
        Guid employeeId,
        DateOnly date,
        List<(PunchKind Kind, DateTimeOffset At)> wanted,
        AttendanceDay? day,
        List<AttendancePunch> existing
    )
    {
        var kept = new List<AttendancePunch>();
        var added = new List<(PunchKind Kind, DateTimeOffset At)>();
        foreach (var punch in wanted)
        {
            var match = existing.FirstOrDefault(e =>
                !kept.Contains(e) && e.Kind == punch.Kind && SameMinute(e.OccurredAt, punch.At)
            );
            if (match is null)
            {
                added.Add(punch);
            }
            else
            {
                kept.Add(match);
            }
        }

        var removed = existing.Except(kept).ToList();
        if (removed.Count == 0 && added.Count == 0)
        {
            return null;
        }

        if (day is null)
        {
            day = new AttendanceDay(employeeId, date);
            db.Add(day);
        }

        db.RemoveRange(removed);
        var inserted = added
            .Select(p => new AttendancePunch(day.Id, p.Kind, p.At, PunchSource.Admin))
            .ToList();
        db.AddRange(inserted);
        // ATT-04: a day whose last punch is removed is removed with it.
        if (kept.Count == 0 && inserted.Count == 0)
        {
            db.Remove(day);
        }

        return (
            day,
            new FieldChange(
                "punches",
                AttendanceWrites.Describe(existing, clock),
                AttendanceWrites.Describe(kept.Concat(inserted), clock)
            )
        );
    }

    // The form edits times to the minute while a person's own punch carries its seconds, so a punch
    // left as it was matches its minute and keeps its exact instant and source (ATT-40).
    private static bool SameMinute(DateTimeOffset a, DateTimeOffset b) =>
        a.ToUnixTimeSeconds() / 60 == b.ToUnixTimeSeconds() / 60;
}

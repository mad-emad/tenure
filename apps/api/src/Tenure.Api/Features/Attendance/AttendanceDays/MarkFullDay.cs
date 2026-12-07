using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceDays;

/// <summary>
/// <c>POST /api/v1/attendance-days/mark-full-day</c>: an Admin writes a full day (check-in at the
/// shift's start, check-out after its full-day hours, source FullDay) for several people on one
/// date. Every person is checked first; the others are written in one transaction; the answer
/// says per person "marked" or "skipped" with the reason (02-rules/attendance.md ATT-42, ATT-43).
/// </summary>
public static class MarkFullDay
{
    public const int MaxPeople = 500;

    public sealed record Request
    {
        /// <summary>Defaults to today; not after today.</summary>
        public DateOnly? Date { get; init; }

        [Required, MinLength(1), MaxLength(MaxPeople)]
        public required IReadOnlyList<Guid> EmployeeIds { get; init; }

        public bool ReplaceExisting { get; init; }
    }

    public sealed record Result(
        Guid EmployeeId,
        string Name,
        bool Marked,
        FullDaySkipReason? Skipped
    );

    public sealed record Response(DateOnly Date, IReadOnlyList<Result> Results);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/mark-full-day", Handle)
            .WithName(nameof(MarkFullDay))
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        Request request,
        AppDbContext db,
        Access access,
        OrgClock clock,
        RowLocks locks,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var date = request.Date ?? clock.Today;
        if (date > clock.Today)
        {
            throw new InvalidRequestException("date", "The date must not be after today.");
        }

        var people = await db.RequireReferencesAsync<Employee>(
            request.EmployeeIds,
            "employeeIds",
            ct
        );
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Employee>(people.Select(p => p.Id), ct);

        var data = await AttendanceData.LoadAsync(
            db,
            [.. people.Select(p => new PersonWindow(p.Id, p.JoiningDate, p.EndDate))],
            date.AddDays(-1),
            date.AddDays(1),
            ct
        );
        var ids = people.Select(p => p.Id).ToList();
        var days = await db.Set<AttendanceDay>()
            .Where(d => ids.Contains(d.EmployeeId) && d.Date == date)
            .ToDictionaryAsync(d => d.EmployeeId, ct);
        var dayIds = days.Values.Select(d => d.Id).ToList();
        var punches = (
            await db.Set<AttendancePunch>()
                .Where(p => dayIds.Contains(p.AttendanceDayId))
                .ToListAsync(ct)
        ).ToLookup(p => p.AttendanceDayId);

        // ATT-43: every person is checked before anything is written.
        var plans = Plan(people, days, punches, data, access, request, date, clock);
        foreach (var x in plans.Where(x => x.Skip is null))
        {
            Write(db, clock, activity, date, x.Person.Id, x.Day, x.Existing, x.CheckIn, x.CheckOut);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Ok(
            new Response(
                date,
                [
                    .. plans.Select(x => new Result(
                        x.Person.Id,
                        x.Person.Name,
                        x.Skip is null,
                        x.Skip
                    )),
                ]
            )
        );
    }

    private static List<PersonPlan> Plan(
        IReadOnlyList<Employee> people,
        Dictionary<Guid, AttendanceDay> days,
        ILookup<Guid, AttendancePunch> punches,
        AttendanceData data,
        Access access,
        Request request,
        DateOnly date,
        OrgClock clock
    ) =>
        [
            .. people
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Id)
                .Select(p =>
                {
                    var existing = days.TryGetValue(p.Id, out var d) ? punches[d.Id].ToList() : [];
                    var plan = AttendanceRules.PlanFullDay(
                        date,
                        access.IsSelf(p.Id),
                        data.Schedule(p.Id),
                        data.Leave(p.Id, date),
                        existing.Count > 0,
                        request.ReplaceExisting,
                        clock.Now,
                        clock.Zone
                    );
                    return new PersonPlan(p, d, existing, plan.Skip, plan.CheckIn, plan.CheckOut);
                }),
        ];

    private sealed record PersonPlan(
        Employee Person,
        AttendanceDay? Day,
        List<AttendancePunch> Existing,
        FullDaySkipReason? Skip,
        DateTimeOffset CheckIn,
        DateTimeOffset CheckOut
    );

    private static void Write(
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        DateOnly date,
        Guid employeeId,
        AttendanceDay? existingDay,
        List<AttendancePunch> existing,
        DateTimeOffset checkInAt,
        DateTimeOffset checkOutAt
    )
    {
        var day = existingDay;
        if (day is null)
        {
            day = new AttendanceDay(employeeId, date);
            db.Add(day);
        }

        db.RemoveRange(existing);
        var checkIn = new AttendancePunch(
            day.Id,
            PunchKind.CheckIn,
            checkInAt,
            PunchSource.FullDay
        );
        var checkOut = new AttendancePunch(
            day.Id,
            PunchKind.CheckOut,
            checkOutAt,
            PunchSource.FullDay
        );
        db.AddRange(checkIn, checkOut);
        // With "Replace existing punches", the removed ones are listed in the event (ATT-42).
        activity.Record(
            ActivityAction.FullDayMarked,
            day,
            new ActivityDetails([
                new FieldChange(
                    "punches",
                    AttendanceWrites.Describe(existing, clock),
                    AttendanceWrites.Describe([checkIn, checkOut], clock)
                ),
            ])
        );
    }
}

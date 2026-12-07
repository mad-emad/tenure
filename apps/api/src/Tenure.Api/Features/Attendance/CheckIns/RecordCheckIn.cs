using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.CheckIns;

/// <summary>
/// <c>POST /api/v1/me/check-ins</c>: the caller checks in or out. The request carries the kind
/// only; the instant comes from the server clock and the work date from SHF-10
/// (02-rules/attendance.md ATT-01 to ATT-04). Answers the caller's state today.
/// </summary>
public static class RecordCheckIn
{
    public sealed record Request
    {
        [Required]
        public required PunchKind? Kind { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(RecordCheckIn))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<TodayResponse>> Handle(
        Request request,
        AppDbContext db,
        CurrentUser user,
        OrgClock clock,
        RowLocks locks,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var me = user.EmployeeId;
        var kind = request.Kind!.Value;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // DM-157: punch writes and leave approvals of one person take turns.
        await locks.LockAsync<Employee>(me, ct);

        var now = clock.Now;
        var local = clock.ToLocalDate(now);
        var window = await AttendanceWrites.WindowAsync(db, me, ct);
        var data = await AttendanceData.LoadAsync(
            db,
            window,
            local.AddDays(-1),
            local.AddDays(1),
            ct
        );
        var schedule = data.Schedule(me);
        var workDate = schedule.WorkDate(now, clock.Zone);
        var (day, punches) = await AttendanceWrites.LoadDayAsync(db, me, workDate, ct);
        var lastIsCheckIn = punches.Count > 0 && punches[^1].Kind == PunchKind.CheckIn;

        if (kind == PunchKind.CheckIn)
        {
            AttendanceWrites.EnsureMayRecord(schedule, data.Leave(me, workDate), workDate);
            if (lastIsCheckIn)
            {
                throw new DomainException(AttendanceErrors.AlreadyCheckedIn);
            }
        }
        else if (!lastIsCheckIn)
        {
            throw new DomainException(AttendanceErrors.NotCheckedIn);
        }

        if (day is null)
        {
            day = new AttendanceDay(me, workDate);
            db.Add(day);
        }

        db.Add(new AttendancePunch(day.Id, kind, now, PunchSource.Self));
        activity.Record(
            kind == PunchKind.CheckIn ? ActivityAction.CheckedIn : ActivityAction.CheckedOut,
            day,
            AttendanceWrites.Describe(kind, now, PunchSource.Self, clock)
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var after = await AttendanceData.LoadAsync(db, window, workDate, workDate, ct);
        return TypedResults.Created(
            "/api/v1/me/attendance",
            TodayResponse.For(after, me, workDate, clock)
        );
    }
}

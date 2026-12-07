using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary>
/// <c>POST /api/v1/me/attendance-corrections</c>: the caller asks to replace the punches of one of
/// their work dates with a proposed check-in and check-out (02-rules/attendance.md ATT-50 to
/// ATT-53). Filing writes nothing to attendance and notifies the approvers; with no eligible
/// decider the system approves it at once (X-47).
/// </summary>
public static class FileAttendanceCorrection
{
    public const int ReasonMinLength = 5;

    public sealed record Request
    {
        /// <summary>The work date to correct.</summary>
        [Required]
        public required DateOnly? Date { get; init; }

        [Required]
        public required DateOnly? CheckInDate { get; init; }

        [Required]
        public required TimeOnly? CheckInTime { get; init; }

        /// <summary>The next date for an overnight shift.</summary>
        [Required]
        public required DateOnly? CheckOutDate { get; init; }

        [Required]
        public required TimeOnly? CheckOutTime { get; init; }

        [
            Required,
            StringLength(AttendanceCorrection.ReasonMaxLength, MinimumLength = ReasonMinLength)
        ]
        public required string Reason
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(FileAttendanceCorrection))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<CorrectionResponse>> Handle(
        Request request,
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        RowLocks locks,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        var me = user.EmployeeId;
        var date = request.Date!.Value;
        var checkIn = clock.ToInstant(request.CheckInDate!.Value, request.CheckInTime!.Value);
        var checkOut = clock.ToInstant(request.CheckOutDate!.Value, request.CheckOutTime!.Value);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Employee>(me, ct);
        var window = await AttendanceWrites.WindowAsync(db, me, ct);
        var data = await AttendanceData.LoadAsync(
            db,
            window,
            date.AddDays(-1),
            date.AddDays(1),
            ct
        );
        EnsureMayFile(data.Schedule(me), data.Leave(me, date), date, checkIn, checkOut, clock);
        await EnsureNoneWaitingAsync(db, me, date, ct);

        var correction = new AttendanceCorrection(me, date, request.Reason, checkIn, checkOut);
        db.Add(correction);
        activity.Record(ActivityAction.Created, correction);

        var deciders = await access.EligibleDecidersAsync(CorrectionApproval.Kind, me, ct);
        if (deciders.Count == 0)
        {
            await CorrectionApproval.TryApproveAutomaticallyAsync(
                db,
                clock,
                activity,
                correction,
                ct
            );
        }
        else
        {
            await CorrectionApproval.NotifyApproversAsync(db, notifier, deciders, correction, ct);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Created(
            $"/api/v1/attendance-corrections/{correction.Id}",
            await CorrectionResponse.LoadAsync(db, access, clock, correction, ct)
        );
    }

    // ATT-52: one Waiting correction per date; the unique index is the final guard (X-44).
    private static async Task EnsureNoneWaitingAsync(
        AppDbContext db,
        Guid employeeId,
        DateOnly date,
        CancellationToken ct
    )
    {
        var waiting = await db.Set<AttendanceCorrection>()
            .AnyAsync(
                c =>
                    c.EmployeeId == employeeId
                    && c.Date == date
                    && c.Status == AttendanceCorrectionStatus.Waiting,
                ct
            );
        if (waiting)
        {
            throw DomainException.Taken("date");
        }
    }

    // ATT-51, in the order it lists the refusals.
    private static void EnsureMayFile(
        PersonSchedule schedule,
        LeavePortion leave,
        DateOnly date,
        DateTimeOffset checkIn,
        DateTimeOffset checkOut,
        OrgClock clock
    )
    {
        if (date > clock.Today)
        {
            throw new DomainException(AttendanceErrors.OutsideEmployment);
        }

        AttendanceWrites.EnsureMayRecord(schedule, leave, date);
        if (checkOut <= checkIn)
        {
            throw DomainException.ForField(AttendanceErrors.InvalidSequence, "checkOutTime");
        }

        if (checkIn > clock.Now)
        {
            throw DomainException.ForField(AttendanceErrors.PunchInFuture, "checkInTime");
        }

        if (checkOut > clock.Now)
        {
            throw DomainException.ForField(AttendanceErrors.PunchInFuture, "checkOutTime");
        }

        if (schedule.WorkDate(checkIn, clock.Zone) != date)
        {
            throw DomainException.ForField(AttendanceErrors.PunchOutsideWorkDate, "checkInDate");
        }

        if (schedule.WorkDate(checkOut, clock.Zone) != date)
        {
            throw DomainException.ForField(AttendanceErrors.PunchOutsideWorkDate, "checkOutDate");
        }
    }
}

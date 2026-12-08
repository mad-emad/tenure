using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.Requests;

public static class CancelLeaveRequest
{
    public sealed record Request
    {
        [StringLength(LeaveRequest.DecisionNoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/cancel", Handle)
            .WithName(nameof(CancelLeaveRequest))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<LeaveRequestResponse>> Handle(
        Guid id,
        Request? request,
        AppDbContext db,
        IWorkCalendar calendar,
        RowLocks locks,
        Access access,
        CurrentUser user,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var leave = await LeaveRequestAccess.LockAsync(db, locks, access, id, ct, decision: false);
        var approved = await CheckCancellationAsync(leave, access, ct);

        var days = await db.Set<LeaveRequestDay>()
            .Where(day => day.LeaveRequestId == id)
            .ToListAsync(ct);
        var first = days.Min(day => day.Date);
        if (approved && first <= clock.Today)
        {
            throw DomainException.StateChanged(leave.Status);
        }

        if (approved && string.IsNullOrEmpty(request?.Note))
        {
            throw new InvalidRequestException(
                "note",
                "Enter a reason for cancelling approved leave."
            );
        }

        leave.Cancel(user.EmployeeId, clock.Now, request?.Note, clock.Today, first, days);
        activity.Record(ActivityAction.Cancelled, leave, approved ? request?.Note : null);
        if (approved)
        {
            notifier.Notify(
                leave.EmployeeId,
                NotificationKind.LeaveCancelled,
                LeaveWorkflow.Target(leave)
            );
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.Ok(
            await LeaveRequestResponse.ReadAsync(leave, db, calendar, access, clock.Today, ct)
        );
    }

    private static async Task<bool> CheckCancellationAsync(
        LeaveRequest leave,
        Access access,
        CancellationToken ct
    )
    {
        if (leave.Status == LeaveRequestStatus.Approved)
        {
            await access.EnsureMayDecideAsync(DecisionKind.Leave, leave.EmployeeId, ct);
            return true;
        }

        var self = access.IsSelf(leave.EmployeeId);
        if (leave.Status == LeaveRequestStatus.Waiting)
        {
            return self ? false : throw new DomainException(CommonErrors.Forbidden);
        }

        if (!self && !await access.CanDecideAsync(DecisionKind.Leave, leave.EmployeeId, ct))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        throw DomainException.StateChanged(leave.Status);
    }
}

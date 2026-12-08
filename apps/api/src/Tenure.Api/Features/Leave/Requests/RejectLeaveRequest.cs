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
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.Requests;

public static class RejectLeaveRequest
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
            .MapPost("/{id:guid}/reject", Handle)
            .WithName(nameof(RejectLeaveRequest))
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
        var leave = await LeaveRequestAccess.LockAsync(db, locks, access, id, ct);
        await LeaveRequestAccess.EnsureMayDecideAsync(access, leave, ct);
        var reason = request?.Note;
        if (string.IsNullOrEmpty(reason))
        {
            throw new InvalidRequestException("note", "Enter a reason for rejecting the request.");
        }

        var days = await db.Set<LeaveRequestDay>()
            .Where(day => day.LeaveRequestId == id)
            .ToListAsync(ct);
        leave.Reject(user.EmployeeId, clock.Now, reason, days);
        activity.Record(ActivityAction.Rejected, leave, reason);
        LeaveWorkflow.NotifyDecision(notifier, leave, "rejected");

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.Ok(
            await LeaveRequestResponse.ReadAsync(leave, db, calendar, access, clock.Today, ct)
        );
    }
}

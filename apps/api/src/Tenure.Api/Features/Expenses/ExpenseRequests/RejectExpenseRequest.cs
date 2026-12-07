using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>POST /api/v1/expense-requests/{id}/reject</c>: the manager of the person or an Admin, never
/// the owner, rejects a Waiting request with a required reason; final, and the owner is notified
/// (02-rules/expenses.md EXP-20, EXP-22, EXP-26). A conditional update on Waiting (X-43).
/// </summary>
public static class RejectExpenseRequest
{
    // The reason is required, but its absence is reported after the access check, so a caller
    // who may not decide gets 403 rather than 400 (AUTHZ-18): no policy covers "manager or Admin".
    public sealed record Request
    {
        [StringLength(ExpenseRequest.DecisionNoteMaxLength)]
        public string? Reason
        {
            get;
            init => field = value is null ? null : TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/reject", Handle)
            .WithName(nameof(RejectExpenseRequest))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<ExpenseRequestResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        var expense = await ExpenseDecision.RequireDecidableAsync(
            db,
            access,
            id,
            DecisionKind.ExpenseClaim,
            ct
        );
        if (string.IsNullOrEmpty(request.Reason))
        {
            throw new InvalidRequestException("reason", "A rejection needs a reason.");
        }

        expense.Reject(user.EmployeeId, clock.Now, request.Reason);
        activity.Record(ActivityAction.Rejected, expense, request.Reason);
        notifier.Notify(
            expense.EmployeeId,
            NotificationKind.ExpenseDecided,
            ExpenseApproval.DecidedTarget(expense)
        );
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(
            await ExpenseRequestResponse.LoadAsync(db, access, clock, expense, ct)
        );
    }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>POST /api/v1/expense-requests/{id}/approve</c>: the manager of the person or an Admin, never
/// the owner, approves a Waiting request with an optional note; the owner is notified. When no
/// Admin but the owner could mark it paid, the system does (02-rules/expenses.md EXP-20, EXP-21,
/// EXP-24, EXP-26). The decision is a conditional update on Waiting (X-43).
/// </summary>
public static class ApproveExpenseRequest
{
    public sealed record Request
    {
        [StringLength(ExpenseRequest.DecisionNoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/approve", Handle)
            .WithName(nameof(ApproveExpenseRequest))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<ExpenseRequestResponse>> Handle(
        Guid id,
        Request? request,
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
        var note = string.IsNullOrEmpty(request?.Note) ? null : request.Note;
        expense.Approve(user.EmployeeId, clock.Now, note);
        activity.Record(ActivityAction.Approved, expense, note);
        notifier.Notify(
            expense.EmployeeId,
            NotificationKind.ExpenseDecided,
            ExpenseApproval.DecidedTarget(expense)
        );
        await ExpenseApproval.TakeAutomaticStepsAsync(access, clock, activity, expense, ct);
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(
            await ExpenseRequestResponse.LoadAsync(db, access, clock, expense, ct)
        );
    }
}

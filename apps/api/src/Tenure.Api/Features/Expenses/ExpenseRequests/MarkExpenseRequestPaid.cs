using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>POST /api/v1/expense-requests/{id}/mark-paid</c>: an Admin, never the owner, marks an
/// Approved request paid; the paid instant is the server's and nothing clears it, and the owner
/// is notified (02-rules/expenses.md EXP-23, EXP-25, EXP-26). A conditional update on Approved
/// (X-43).
/// </summary>
public static class MarkExpenseRequestPaid
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/mark-paid", Handle)
            .WithName(nameof(MarkExpenseRequestPaid))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<ExpenseRequestResponse>> Handle(
        Guid id,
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
            DecisionKind.ExpensePayment,
            ct
        );
        expense.MarkPaid(user.EmployeeId, clock.Now);
        activity.Record(ActivityAction.Paid, expense);
        notifier.Notify(
            expense.EmployeeId,
            NotificationKind.ExpensePaid,
            ExpenseApproval.Target(expense)
        );
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(
            await ExpenseRequestResponse.LoadAsync(db, access, clock, expense, ct)
        );
    }
}

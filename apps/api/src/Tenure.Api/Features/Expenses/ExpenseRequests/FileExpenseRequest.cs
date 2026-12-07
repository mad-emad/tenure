using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>POST /api/v1/me/expense-requests</c>: the caller files an expense request for themselves,
/// never for someone else, with 1 to 50 items; it is Waiting and its approvers are notified, or
/// with no eligible decider the system takes its steps at once (02-rules/expenses.md EXP-10 to
/// EXP-12, EXP-24, EXP-26; X-47).
/// </summary>
public static class FileExpenseRequest
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(FileExpenseRequest))
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<ExpenseRequestResponse>> Handle(
        ExpenseRequestInput request,
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        FileUploads uploads,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        // ISO-03: the person is the session's; the body names nobody.
        var expense = new ExpenseRequest(user.EmployeeId, request.Title);
        db.Add(expense);
        await request.ApplyAsync(db, uploads, expense, isNew: true, clock.Today, ct);
        activity.Record(ActivityAction.Created, expense);
        await ExpenseApproval.TakeAutomaticStepsAsync(access, clock, activity, expense, ct);
        if (expense.Status == ExpenseRequestStatus.Waiting)
        {
            await ExpenseApproval.NotifyApproversAsync(db, access, notifier, expense, ct);
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.Created(
            $"/api/v1/expense-requests/{expense.Id}",
            await ExpenseRequestResponse.LoadAsync(db, access, clock, expense, ct)
        );
    }
}

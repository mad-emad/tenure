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
/// <c>PUT /api/v1/expense-requests/{id}</c>: while the request is Waiting its owner changes the
/// title and adds, changes and removes items, at least one remaining; removed items take their
/// values and receipts with them. The status and the deciders do not change
/// (02-rules/expenses.md EXP-14, EXP-16, EXP-25).
/// </summary>
public static class UpdateExpenseRequest
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateExpenseRequest))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<ExpenseRequestResponse>> Handle(
        Guid id,
        ExpenseRequestInput request,
        AppDbContext db,
        RowLocks locks,
        Access access,
        OrgClock clock,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<ExpenseRequest>(id, ct);
        var expense = await ExpenseDecision.RequireOwnWaitingAsync(db, access, id, ct);
        var changes = await request.ApplyAsync(db, uploads, expense, isNew: false, clock.Today, ct);
        if (changes.Count > 0)
        {
            expense.Retitle(request.Title);
            // The row is written even when only items changed, so a decision taken meanwhile
            // fails this save on the status (X-43).
            db.Entry(expense).Property(e => e.Title).IsModified = true;
            activity.Record(ActivityAction.Updated, expense, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);

        return TypedResults.Ok(
            await ExpenseRequestResponse.LoadAsync(db, access, clock, expense, ct)
        );
    }
}

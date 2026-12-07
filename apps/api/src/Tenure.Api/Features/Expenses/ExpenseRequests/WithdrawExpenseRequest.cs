using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>POST /api/v1/expense-requests/{id}/withdraw</c>: the owner removes their Waiting request; it
/// is deleted with its items, their values and receipts, and the audit event records it
/// (02-rules/expenses.md EXP-15, X-41, DM-111).
/// </summary>
public static class WithdrawExpenseRequest
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/withdraw", Handle)
            .WithName(nameof(WithdrawExpenseRequest))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        RowLocks locks,
        Access access,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<ExpenseRequest>(id, ct);
        var expense = await ExpenseDecision.RequireOwnWaitingAsync(db, access, id, ct);
        var itemIds = await db.Set<ExpenseItem>()
            .Where(i => i.ExpenseRequestId == id)
            .Select(i => i.Id)
            .ToListAsync(ct);
        await uploads.DeleteForOwnersAsync(FileOwnerKind.ExpenseItemAttachment, itemIds, ct);
        db.Remove(expense);
        activity.Record(ActivityAction.Withdrawn, expense);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);
        return TypedResults.NoContent();
    }
}

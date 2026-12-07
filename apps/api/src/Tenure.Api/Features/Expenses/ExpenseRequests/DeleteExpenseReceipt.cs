using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>DELETE /api/v1/expense-requests/{id}/items/{itemId}/receipts/{receiptId}</c>: while the
/// request is Waiting its owner removes one receipt from an item; sample bytes stay untouched
/// (02-rules/expenses.md EXP-14, EXP-16; X-64; DM-111).
/// </summary>
public static class DeleteExpenseReceipt
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/items/{itemId:guid}/receipts/{receiptId:guid}", Handle)
            .WithName(nameof(DeleteExpenseReceipt))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid itemId,
        Guid receiptId,
        AppDbContext db,
        RowLocks locks,
        Access access,
        IFileStore store,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<ExpenseRequest>(id, ct);
        var expense = await ExpenseDecision.RequireOwnWaitingAsync(db, access, id, ct);
        var item = await db.Set<ExpenseItem>()
            .SingleOrDefaultAsync(i => i.Id == itemId && i.ExpenseRequestId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        var stored = await db.Set<StoredFile>()
            .SingleOrDefaultAsync(
                f =>
                    f.Id == receiptId
                    && f.OwnerKind == FileOwnerKind.ExpenseItemAttachment
                    && f.OwnerId == item.Id,
                ct
            )
            ?? throw new DomainException(CommonErrors.NotFound);

        db.Remove(stored);
        // The request row is written, so a decision taken meanwhile fails this save (X-43).
        db.Entry(expense).Property(e => e.Title).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            expense,
            new ActivityDetails([
                new FieldChange("receiptRemoved", $"{item.Title}: {stored.FileName}", null),
            ])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        if (!stored.IsSample)
        {
            await store.DeleteAsync(stored.StorageKey, ct);
        }

        return TypedResults.NoContent();
    }
}

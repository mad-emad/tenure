using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>POST /api/v1/expense-requests/{id}/items/{itemId}/receipts</c>: while the request is Waiting
/// its owner adds one receipt to an item, an uploaded PDF or image or, in a demo organization, a
/// built-in sample; an item has at most five (02-rules/expenses.md EXP-12, EXP-14; X-60, X-61,
/// X-64; DM-111).
/// </summary>
public static class AddExpenseReceipt
{
    public const int SampleKeyMaxLength = 100;

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/items/{itemId:guid}/receipts", Handle)
            .WithName(nameof(AddExpenseReceipt))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<ExpenseReceiptResponse>> Handle(
        Guid id,
        Guid itemId,
        IFormFile? file,
        [FromForm, StringLength(SampleKeyMaxLength)] string? sampleKey,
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
        var item = await db.Set<ExpenseItem>()
            .SingleOrDefaultAsync(i => i.Id == itemId && i.ExpenseRequestId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        var count = await db.Set<StoredFile>()
            .CountAsync(
                f => f.OwnerKind == FileOwnerKind.ExpenseItemAttachment && f.OwnerId == item.Id,
                ct
            );
        if (count >= ExpensesRules.MaxReceipts)
        {
            throw new InvalidRequestException(
                "file",
                $"An item has at most {ExpensesRules.MaxReceipts} receipts."
            );
        }

        var stored = await uploads.AttachAsync(
            file,
            TextInput.Clean(sampleKey),
            FileOwnerKind.ExpenseItemAttachment,
            item.Id,
            FilePurpose.Document,
            "file",
            ct
        );
        // The request row is written, so a decision taken meanwhile fails this save (X-43).
        db.Entry(expense).Property(e => e.Title).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            expense,
            new ActivityDetails([
                new FieldChange("receiptAdded", null, $"{item.Title}: {stored.FileName}"),
            ])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Created(
            ExpenseRequestResponse.FileUrl(stored.Id),
            new ExpenseReceiptResponse(
                stored.Id,
                stored.FileName,
                stored.ContentType,
                stored.SizeBytes,
                ExpenseRequestResponse.FileUrl(stored.Id)
            )
        );
    }
}

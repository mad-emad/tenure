using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.EmployeeDocuments;

public static class DeleteEmployeeDocument
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteEmployeeDocument))
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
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
        await locks.LockAsync<EmployeeDocument>(id, ct);
        var doc = await db.RequireAsync<EmployeeDocument>(id, ct);
        var self = access.IsSelf(doc.EmployeeId);
        if (!self && !access.IsAdmin)
            throw new DomainException(CommonErrors.Forbidden);
        // The owner's document was decided meanwhile (X-43): a conflict, so the page reloads it.
        if (!DocumentsRules.CanDelete(doc.Status, access.IsAdmin, self))
            throw DomainException.StateChanged(doc.Status);
        await uploads.DeleteForOwnerAsync(FileOwnerKind.EmployeeDocumentFile, id, ct);
        db.RemoveRange(
            await db.Set<EmployeeDocumentFieldValue>()
                .Where(v => v.EmployeeDocumentId == id)
                .ToListAsync(ct)
        );
        db.Remove(doc);
        activity.Record(ActivityAction.Deleted, doc);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);
        return TypedResults.NoContent();
    }
}

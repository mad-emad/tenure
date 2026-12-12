using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.OrganizationDocuments;

public static class DeleteOrganizationDocumentFile
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/files/{fileId:guid}", Handle)
            .WithName(nameof(DeleteOrganizationDocumentFile))
            .ProducesProblem(404)
            .ProducesProblem(409)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid fileId,
        AppDbContext db,
        RowLocks locks,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<OrganizationDocument>(id, ct);
        var doc = await db.RequireAsync<OrganizationDocument>(id, ct);
        var files = await db.Set<StoredFile>()
            .Where(f => f.OwnerKind == FileOwnerKind.OrganizationDocumentFile && f.OwnerId == id)
            .ToListAsync(ct);
        var file = files.SingleOrDefault(f => f.Id == fileId)
            ?? throw new DomainException(CommonErrors.NotFound);
        if (files.Count == 1)
            throw new DomainException(
                CommonErrors.Conflict,
                "Attach another file before removing the last file."
            );
        uploads.Delete(file);
        db.Entry(doc).Property(d => d.Name).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            doc,
            new ActivityDetails([new FieldChange("attachmentRemoved", file.FileName, null)])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);
        return TypedResults.NoContent();
    }
}

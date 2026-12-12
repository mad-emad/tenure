using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.OrganizationDocuments;

public static class DeleteOrganizationDocument
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteOrganizationDocument))
            .ProducesProblem(404)
            .ProducesProblem(409)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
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
        await uploads.DeleteForOwnerAsync(FileOwnerKind.OrganizationDocumentFile, id, ct);
        db.Remove(doc);
        activity.Record(ActivityAction.Deleted, doc);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);
        return TypedResults.NoContent();
    }
}

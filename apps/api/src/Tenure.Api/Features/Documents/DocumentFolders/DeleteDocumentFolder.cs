using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentFolders;

public static class DeleteDocumentFolder
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteDocumentFolder))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var folder = await db.RequireAsync<DocumentFolder>(id, ct);
        if (folder.Kind == DocumentFolderKind.Employee)
        {
            var types = await db.Set<DocumentType>()
                .CountAsync(t => t.DocumentFolderId == folder.Id, ct);
            if (types > 0)
            {
                throw DomainException.InUse(EntityReferences.Of((nameof(DocumentType), types)));
            }
        }
        else
        {
            var docs = await db.Set<OrganizationDocument>()
                .CountAsync(d => d.DocumentFolderId == folder.Id, ct);
            if (docs > 0)
            {
                throw DomainException.InUse(
                    EntityReferences.Of((nameof(OrganizationDocument), docs))
                );
            }
        }

        db.Remove(folder);
        activity.Record(ActivityAction.Deleted, folder);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

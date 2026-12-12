using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentFolders;

public static class GetDocumentFolder
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetDocumentFolder))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<DocumentFolderResponse>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var folder = await db.RequireAsync<DocumentFolder>(id, ct);
        var count =
            folder.Kind == DocumentFolderKind.Employee
                ? await db.Set<DocumentType>().CountAsync(t => t.DocumentFolderId == folder.Id, ct)
                : await db.Set<OrganizationDocument>()
                    .CountAsync(d => d.DocumentFolderId == folder.Id, ct);

        return TypedResults.Ok(
            new DocumentFolderResponse(
                folder.Id,
                folder.Kind,
                folder.Name,
                folder.Description,
                count
            )
        );
    }
}

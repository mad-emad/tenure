using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentTypes;

/// <summary>
/// <c>GET /api/v1/document-types/options</c>: every document type with its flags and custom fields
/// in display order, for filters and upload forms (DOC-06).
/// </summary>
public static class ListDocumentTypeOptions
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListDocumentTypeOptions))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<List<DocumentTypeResponse>>> Handle(
        Guid? documentFolderId,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var query =
            from type in db.Set<DocumentType>().AsNoTracking()
            join folder in db.Set<DocumentFolder>().AsNoTracking()
                on type.DocumentFolderId equals folder.Id
            select new { Type = type, FolderName = folder.Name };

        if (documentFolderId is { } folderId)
        {
            query = query.Where(r => r.Type.DocumentFolderId == folderId);
        }

        var rows = await query
            .OrderBy(r => r.FolderName)
            .ThenBy(r => r.Type.Name)
            .ThenBy(r => r.Type.Id)
            .ToListAsync(ct);

        var typeIds = rows.Select(r => r.Type.Id).ToList();
        var fieldsByType = (
            await db.Set<DocumentTypeField>()
                .AsNoTracking()
                .Where(f => typeIds.Contains(f.DocumentTypeId))
                .OrderBy(f => f.Position)
                .ThenBy(f => f.Id)
                .ToListAsync(ct)
        ).ToLookup(
            f => f.DocumentTypeId,
            f => new DocumentTypeFieldResponse(f.Id, f.Name, f.FieldType, f.IsMandatory, f.Position)
        );

        var items = rows.Select(r => new DocumentTypeResponse(
                r.Type.Id,
                r.Type.DocumentFolderId,
                r.FolderName,
                r.Type.Name,
                r.Type.Description,
                r.Type.IsMandatory,
                r.Type.RequiresFile,
                r.Type.RequiresVerification,
                r.Type.HasExpiry,
                [.. fieldsByType[r.Type.Id]],
                0
            ))
            .ToList();

        return TypedResults.Ok(items);
    }
}

using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Documents.DocumentTypes;

public sealed record DocumentTypeFieldResponse(
    Guid Id,
    string Name,
    CustomFieldType FieldType,
    bool IsMandatory,
    int Position
);

public sealed record DocumentTypeResponse(
    Guid Id,
    Guid DocumentFolderId,
    string FolderName,
    string Name,
    string Description,
    bool IsMandatory,
    bool RequiresFile,
    bool RequiresVerification,
    bool HasExpiry,
    IReadOnlyList<DocumentTypeFieldResponse> Fields,
    int DocumentCount
)
{
    public static async Task<DocumentTypeResponse?> LoadAsync(
        AppDbContext db,
        Guid id,
        CancellationToken ct
    )
    {
        var row = await (
            from type in db.Set<DocumentType>().AsNoTracking()
            join folder in db.Set<DocumentFolder>().AsNoTracking()
                on type.DocumentFolderId equals folder.Id
            where type.Id == id
            select new
            {
                Type = type,
                FolderName = folder.Name,
                DocumentCount = db.Set<EmployeeDocument>().Count(d => d.DocumentTypeId == type.Id),
            }
        ).SingleOrDefaultAsync(ct);

        if (row is null)
        {
            return null;
        }

        var fields = await db.Set<DocumentTypeField>()
            .AsNoTracking()
            .Where(f => f.DocumentTypeId == id)
            .OrderBy(f => f.Position)
            .ThenBy(f => f.Id)
            .Select(f => new DocumentTypeFieldResponse(
                f.Id,
                f.Name,
                f.FieldType,
                f.IsMandatory,
                f.Position
            ))
            .ToListAsync(ct);

        return new DocumentTypeResponse(
            row.Type.Id,
            row.Type.DocumentFolderId,
            row.FolderName,
            row.Type.Name,
            row.Type.Description,
            row.Type.IsMandatory,
            row.Type.RequiresFile,
            row.Type.RequiresVerification,
            row.Type.HasExpiry,
            fields,
            row.DocumentCount
        );
    }
}

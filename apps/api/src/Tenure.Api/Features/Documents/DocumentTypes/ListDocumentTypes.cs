using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentTypes;

public static class ListDocumentTypes
{
    public sealed record Item(
        Guid Id,
        Guid DocumentFolderId,
        string FolderName,
        string Name,
        string Description,
        bool IsMandatory,
        bool RequiresFile,
        bool RequiresVerification,
        bool HasExpiry,
        int FieldCount,
        int DocumentCount
    );

    private sealed class Row
    {
        public Guid Id { get; init; }
        public Guid DocumentFolderId { get; init; }
        public string FolderName { get; init; } = "";
        public string Name { get; init; } = "";
        public string Description { get; init; } = "";
        public bool IsMandatory { get; init; }
        public bool RequiresFile { get; init; }
        public bool RequiresVerification { get; init; }
        public bool HasExpiry { get; init; }
        public int FieldCount { get; init; }
        public int DocumentCount { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("name")
    {
        ["name"] = r => r.Name,
        ["folder"] = r => r.FolderName,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListDocumentTypes))
            .WithDescription("`q` searches the document type name.")
            // The Admin's settings list: its document counts cover other people's documents
            // (DOC-42); everyone else reads types through /options and /{id} (DOC-06).
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        Guid? documentFolderId,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var query =
            from type in db.Set<DocumentType>().AsNoTracking()
            join folder in db.Set<DocumentFolder>().AsNoTracking()
                on type.DocumentFolderId equals folder.Id
            select new Row
            {
                Id = type.Id,
                DocumentFolderId = type.DocumentFolderId,
                FolderName = folder.Name,
                Name = type.Name,
                Description = type.Description,
                IsMandatory = type.IsMandatory,
                RequiresFile = type.RequiresFile,
                RequiresVerification = type.RequiresVerification,
                HasExpiry = type.HasExpiry,
                FieldCount = db.Set<DocumentTypeField>().Count(f => f.DocumentTypeId == type.Id),
                DocumentCount = db.Set<EmployeeDocument>().Count(d => d.DocumentTypeId == type.Id),
            };

        if (documentFolderId is { } folderId)
        {
            query = query.Where(r => r.DocumentFolderId == folderId);
        }

        var page = await query
            .WhereSearch(paging.Q, r => r.Name)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(
            new PagedResponse<Item>(
                [
                    .. page.Items.Select(r => new Item(
                        r.Id,
                        r.DocumentFolderId,
                        r.FolderName,
                        r.Name,
                        r.Description,
                        r.IsMandatory,
                        r.RequiresFile,
                        r.RequiresVerification,
                        r.HasExpiry,
                        r.FieldCount,
                        r.DocumentCount
                    )),
                ],
                page.Total,
                page.Page,
                page.PageSize
            )
        );
    }
}

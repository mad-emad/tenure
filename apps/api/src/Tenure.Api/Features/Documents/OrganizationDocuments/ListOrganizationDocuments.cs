using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.OrganizationDocuments;

public static class ListOrganizationDocuments
{
    public sealed record FileInfo(Guid Id, string Name, string Url);

    public sealed record Item(
        Guid Id,
        Guid DocumentFolderId,
        string FolderName,
        string Name,
        string Description,
        DateOnly? ExpiresOn,
        DocumentsRules.ExpiryState Expiry,
        DateTimeOffset UpdatedAt,
        IReadOnlyList<FileInfo> Files,
        bool CanManage
    );

    private static readonly SortKeys<OrganizationDocument> Sorts = new("name")
    {
        ["name"] = d => d.Name,
        ["updatedAt"] = d => d.UpdatedAt,
        ["expiresOn"] = d => d.ExpiresOn,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListOrganizationDocuments))
            .WithDescription(
                "`q` searches document name. `sort` accepts `name`, `updatedAt` or `expiresOn`."
            )
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        Guid? documentFolderId,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var query = db.Set<OrganizationDocument>()
            .AsNoTracking()
            .WhereSearch(paging.Q, d => d.Name);
        if (documentFolderId is { } folder)
            query = query.Where(d => d.DocumentFolderId == folder);
        var page = await query.SortBy(paging.Sort, Sorts).ToPagedResponseAsync(paging, ct);
        var ids = page.Items.Select(d => d.Id).ToList();
        var folderIds = page.Items.Select(d => d.DocumentFolderId).Distinct().ToList();
        var names = await db.Set<DocumentFolder>()
            .Where(f => folderIds.Contains(f.Id))
            .ToDictionaryAsync(f => f.Id, f => f.Name, ct);
        var files = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f =>
                f.OwnerKind == FileOwnerKind.OrganizationDocumentFile && ids.Contains(f.OwnerId)
            )
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.Id)
            .ToListAsync(ct);
        var lookup = files.ToLookup(f => f.OwnerId);
        var items = page
            .Items.Select(d => new Item(
                d.Id,
                d.DocumentFolderId,
                names[d.DocumentFolderId],
                d.Name,
                d.Description,
                d.ExpiresOn,
                DocumentsRules.GetExpiryState(d.ExpiresOn, clock.Today),
                d.UpdatedAt,
                lookup[d.Id]
                    .Select(f => new FileInfo(f.Id, f.FileName, $"/api/v1/files/{f.Id}"))
                    .ToList(),
                access.IsAdmin
            ))
            .ToList();
        return TypedResults.Ok(
            new PagedResponse<Item>(items, page.Total, page.Page, page.PageSize)
        );
    }
}

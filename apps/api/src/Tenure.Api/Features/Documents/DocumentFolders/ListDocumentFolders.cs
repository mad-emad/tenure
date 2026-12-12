using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentFolders;

public static class ListDocumentFolders
{
    public sealed record Item(
        Guid Id,
        DocumentFolderKind Kind,
        string Name,
        string Description,
        int ItemCount
    );

    private sealed class Row
    {
        public Guid Id { get; init; }
        public DocumentFolderKind Kind { get; init; }
        public string Name { get; init; } = "";
        public string Description { get; init; } = "";
        public int ItemCount { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("name") { ["name"] = r => r.Name };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListDocumentFolders))
            .WithDescription("`q` searches the folder name.")
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        DocumentFolderKind? kind,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var folders = db.Set<DocumentFolder>().AsNoTracking();
        if (kind is { } k)
        {
            folders = folders.Where(f => f.Kind == k);
        }

        var page = await folders
            .Select(f => new Row
            {
                Id = f.Id,
                Kind = f.Kind,
                Name = f.Name,
                Description = f.Description,
                ItemCount =
                    f.Kind == DocumentFolderKind.Employee
                        ? db.Set<DocumentType>().Count(t => t.DocumentFolderId == f.Id)
                        : db.Set<OrganizationDocument>().Count(d => d.DocumentFolderId == f.Id),
            })
            .WhereSearch(paging.Q, r => r.Name)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(
            new PagedResponse<Item>(
                [
                    .. page.Items.Select(r => new Item(
                        r.Id,
                        r.Kind,
                        r.Name,
                        r.Description,
                        r.ItemCount
                    )),
                ],
                page.Total,
                page.Page,
                page.PageSize
            )
        );
    }
}

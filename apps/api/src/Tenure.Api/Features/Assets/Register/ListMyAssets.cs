using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>GET /api/v1/me/assets</c>: assets currently held by the signed-in employee (name, tag,
/// type, condition, assigned since, and photos); never exposes the register or history
/// (02-rules/assets.md AST-40, 04-security.md ISO-03).
/// </summary>
public static class ListMyAssets
{
    public sealed record Item(
        Guid Id,
        string Name,
        string Tag,
        string CategoryName,
        string TypeName,
        string TypeIcon,
        TagColor TypeColor,
        AssetCondition Condition,
        DateTimeOffset? AssignedAt,
        IReadOnlyList<AssetPhotoResponse> Photos
    );

    private sealed class Row
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public string Tag { get; init; } = "";
        public string CategoryName { get; init; } = "";
        public string TypeName { get; init; } = "";
        public string TypeIcon { get; init; } = "";
        public TagColor TypeColor { get; init; }
        public AssetCondition Condition { get; init; }
        public DateTimeOffset? AssignedAt { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("name")
    {
        ["name"] = r => r.Name,
        ["tag"] = r => r.Tag,
        ["assignedAt"] = r => r.AssignedAt,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListMyAssets))
            .WithDescription("`q` searches the asset name and asset tag.")
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        Access access,
        CancellationToken ct
    )
    {
        var mine = access.Scope(
            db.Set<Asset>()
                .AsNoTracking()
                .Where(a => a.Status == AssetStatus.Assigned && a.HolderId != null),
            ListScope.Me,
            a => a.HolderId!.Value
        );

        var query =
            from asset in mine
            join type in db.Set<AssetType>().AsNoTracking() on asset.AssetTypeId equals type.Id
            join category in db.Set<AssetCategory>().AsNoTracking()
                on type.AssetCategoryId equals category.Id
            select new Row
            {
                Id = asset.Id,
                Name = asset.Name,
                Tag = asset.Tag,
                CategoryName = category.Name,
                TypeName = type.Name,
                TypeIcon = type.Icon,
                TypeColor = type.Color,
                Condition = asset.Condition,
                AssignedAt = db.Set<AssetHistoryEntry>()
                    .Where(h => h.AssetId == asset.Id && h.Kind == AssetHistoryKind.Assigned)
                    .Max(h => (DateTimeOffset?)h.OccurredAt),
            };

        var page = await query
            .WhereSearch(paging.Q, r => r.Name, r => r.Tag)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        var photosByAsset = await LoadPhotosAsync(db, [.. page.Items.Select(r => r.Id)], ct);
        var items = page
            .Items.Select(r => new Item(
                r.Id,
                r.Name,
                r.Tag,
                r.CategoryName,
                r.TypeName,
                r.TypeIcon,
                r.TypeColor,
                r.Condition,
                r.AssignedAt,
                photosByAsset.GetValueOrDefault(r.Id, [])
            ))
            .ToList();

        return TypedResults.Ok(
            new PagedResponse<Item>(items, page.Total, page.Page, page.PageSize)
        );
    }

    private static async Task<Dictionary<Guid, List<AssetPhotoResponse>>> LoadPhotosAsync(
        AppDbContext db,
        List<Guid> assetIds,
        CancellationToken ct
    )
    {
        if (assetIds.Count == 0)
        {
            return [];
        }

        var files = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.AssetImage && assetIds.Contains(f.OwnerId))
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.Id)
            .ToListAsync(ct);

        return files
            .GroupBy(f => f.OwnerId)
            .ToDictionary(
                g => g.Key,
                g =>
                    g.Select(f => new AssetPhotoResponse(
                            f.Id,
                            f.FileName,
                            f.ContentType,
                            f.SizeBytes,
                            AssetResponse.FileUrl(f.Id)
                        ))
                        .ToList()
            );
    }
}

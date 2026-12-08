using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.AssetCategories;

/// <summary>
/// <c>GET /api/v1/asset-categories</c>: paged list of asset categories with type and asset counts
/// (02-rules/assets.md AST-01, AST-04).
/// </summary>
public static class ListAssetCategories
{
    public sealed record Item(
        Guid Id,
        string Name,
        string Description,
        int TypeCount,
        int AssetCount
    );

    private static readonly SortKeys<AssetCategory> Sorts = new("name") { ["name"] = c => c.Name };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListAssetCategories))
            .WithDescription("`q` searches the category name.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var page = await db.Set<AssetCategory>()
            .AsNoTracking()
            .WhereSearch(paging.Q, c => c.Name)
            .SortBy(paging.Sort, Sorts)
            .Select(c => new Item(
                c.Id,
                c.Name,
                c.Description,
                db.Set<AssetType>().Count(t => t.AssetCategoryId == c.Id),
                (
                    from asset in db.Set<Asset>()
                    join type in db.Set<AssetType>() on asset.AssetTypeId equals type.Id
                    where type.AssetCategoryId == c.Id
                    select asset.Id
                ).Count()
            ))
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(page);
    }
}

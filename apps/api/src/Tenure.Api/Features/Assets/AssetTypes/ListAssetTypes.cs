using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Assets.AssetTypes;

public static class ListAssetTypes
{
    public sealed record Item(
        Guid Id,
        Guid AssetCategoryId,
        string CategoryName,
        string Name,
        string Description,
        string Icon,
        TagColor Color,
        int AssetCount
    );

    private sealed class Row
    {
        public Guid Id { get; init; }
        public Guid AssetCategoryId { get; init; }
        public string CategoryName { get; init; } = "";
        public string Name { get; init; } = "";
        public string Description { get; init; } = "";
        public string Icon { get; init; } = "";
        public TagColor Color { get; init; }
        public int AssetCount { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("name")
    {
        ["name"] = r => r.Name,
        ["category"] = r => r.CategoryName,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListAssetTypes))
            .WithDescription("`q` searches the asset type name.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        Guid? assetCategoryId,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var query =
            from type in db.Set<AssetType>().AsNoTracking()
            join category in db.Set<AssetCategory>().AsNoTracking()
                on type.AssetCategoryId equals category.Id
            select new Row
            {
                Id = type.Id,
                AssetCategoryId = type.AssetCategoryId,
                CategoryName = category.Name,
                Name = type.Name,
                Description = type.Description,
                Icon = type.Icon,
                Color = type.Color,
                AssetCount = db.Set<Asset>().Count(a => a.AssetTypeId == type.Id),
            };

        if (assetCategoryId is { } catId)
        {
            query = query.Where(r => r.AssetCategoryId == catId);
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
                        r.AssetCategoryId,
                        r.CategoryName,
                        r.Name,
                        r.Description,
                        r.Icon,
                        r.Color,
                        r.AssetCount
                    )),
                ],
                page.Total,
                page.Page,
                page.PageSize
            )
        );
    }
}

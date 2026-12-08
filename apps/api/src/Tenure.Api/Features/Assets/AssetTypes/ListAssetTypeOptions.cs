using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Assets.AssetTypes;

public static class ListAssetTypeOptions
{
    public sealed record Item(
        Guid Id,
        Guid AssetCategoryId,
        string Name,
        string Icon,
        TagColor Color
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListAssetTypeOptions))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<List<Item>>> Handle(
        Guid? assetCategoryId,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var query = db.Set<AssetType>().AsNoTracking();
        if (assetCategoryId is { } catId)
        {
            query = query.Where(t => t.AssetCategoryId == catId);
        }

        var options = await query
            .OrderBy(t => t.Name)
            .ThenBy(t => t.Id)
            .Select(t => new Item(t.Id, t.AssetCategoryId, t.Name, t.Icon, t.Color))
            .ToListAsync(ct);

        return TypedResults.Ok(options);
    }
}

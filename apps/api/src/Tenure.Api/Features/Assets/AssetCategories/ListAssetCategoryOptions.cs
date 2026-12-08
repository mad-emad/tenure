using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.AssetCategories;

/// <summary>
/// <c>GET /api/v1/asset-categories/options</c>: unpaged asset category list sorted by name for
/// pickers and filters (05-architecture.md API-59).
/// </summary>
public static class ListAssetCategoryOptions
{
    public sealed record Item(Guid Id, string Name);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListAssetCategoryOptions))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<List<Item>>> Handle(AppDbContext db, CancellationToken ct)
    {
        var options = await db.Set<AssetCategory>()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(c => new Item(c.Id, c.Name))
            .ToListAsync(ct);
        return TypedResults.Ok(options);
    }
}

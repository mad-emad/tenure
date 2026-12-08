using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.AssetCategories;

public static class GetAssetCategory
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetAssetCategory))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Results<Ok<AssetCategoryResponse>, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var category = await db.Set<AssetCategory>()
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new AssetCategoryResponse(c.Id, c.Name, c.Description))
            .SingleOrDefaultAsync(ct);

        return category is null ? TypedResults.NotFound() : TypedResults.Ok(category);
    }
}

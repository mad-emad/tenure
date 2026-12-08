using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.AssetTypes;

public static class GetAssetType
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetAssetType))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Results<Ok<AssetTypeResponse>, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var type = await (
            from t in db.Set<AssetType>().AsNoTracking()
            join c in db.Set<AssetCategory>().AsNoTracking() on t.AssetCategoryId equals c.Id
            where t.Id == id
            select new AssetTypeResponse(
                t.Id,
                t.AssetCategoryId,
                c.Name,
                t.Name,
                t.Description,
                t.Icon,
                t.Color
            )
        ).SingleOrDefaultAsync(ct);

        return type is null ? TypedResults.NotFound() : TypedResults.Ok(type);
    }
}

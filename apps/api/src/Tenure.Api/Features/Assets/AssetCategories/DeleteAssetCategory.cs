using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.AssetCategories;

/// <summary>
/// <c>DELETE /api/v1/asset-categories/{id}</c>: refused while the category has types or assets
/// (02-rules/assets.md AST-03, X-32).
/// </summary>
public static class DeleteAssetCategory
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteAssetCategory))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var category = await db.RequireAsync<AssetCategory>(id, ct);
        var typeCount = await db.Set<AssetType>().CountAsync(t => t.AssetCategoryId == id, ct);
        var assetCount = await (
            from asset in db.Set<Asset>()
            join type in db.Set<AssetType>() on asset.AssetTypeId equals type.Id
            where type.AssetCategoryId == id
            select asset.Id
        ).CountAsync(ct);

        var references = EntityReferences.Of(("AssetType", typeCount), ("Asset", assetCount));
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        db.Remove(category);
        activity.Record(ActivityAction.Deleted, category);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

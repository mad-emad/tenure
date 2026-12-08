using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.AssetTypes;

/// <summary>
/// <c>DELETE /api/v1/asset-types/{id}</c>: refused while any asset refers to the type
/// (02-rules/assets.md AST-03, X-32).
/// </summary>
public static class DeleteAssetType
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteAssetType))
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
        var type = await db.RequireAsync<AssetType>(id, ct);
        var assetCount = await db.Set<Asset>().CountAsync(a => a.AssetTypeId == id, ct);
        var references = EntityReferences.Of(("Asset", assetCount));
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        db.Remove(type);
        activity.Record(ActivityAction.Deleted, type);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>DELETE /api/v1/assets/{id}</c>: deletes an asset together with its history and photos;
/// refused while Assigned (02-rules/assets.md AST-13, X-32).
/// </summary>
public static class DeleteAsset
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteAsset))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var asset = await db.RequireAsync<Asset>(id, ct);
        if (asset.Status == AssetStatus.Assigned)
        {
            throw DomainException.InUse(EntityReferences.Of(("Employee", 1)));
        }

        await uploads.DeleteForOwnerAsync(FileOwnerKind.AssetImage, asset.Id, ct);
        db.Remove(asset);
        activity.Record(ActivityAction.Deleted, asset);
        await uploads.SaveAsync(ct);
        return TypedResults.NoContent();
    }
}

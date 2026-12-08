using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>DELETE /api/v1/assets/{id}/photos/{photoId}</c>: removes one photo from an asset
/// (02-rules/assets.md AST-10, AST-12, DM-111).
/// </summary>
public static class DeleteAssetPhoto
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/photos/{photoId:guid}", Handle)
            .WithName(nameof(DeleteAssetPhoto))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid photoId,
        AppDbContext db,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var asset = await db.RequireAsync<Asset>(id, ct);
        var stored = await db.Set<StoredFile>()
            .SingleOrDefaultAsync(
                f =>
                    f.Id == photoId
                    && f.OwnerKind == FileOwnerKind.AssetImage
                    && f.OwnerId == asset.Id,
                ct
            )
            ?? throw new DomainException(CommonErrors.NotFound);

        uploads.Delete(stored);
        activity.Record(
            ActivityAction.Updated,
            asset,
            new ActivityDetails([new FieldChange("photoRemoved", stored.FileName, null)])
        );
        await uploads.SaveAsync(ct);
        return TypedResults.NoContent();
    }
}

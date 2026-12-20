using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>POST /api/v1/assets/{id}/photos</c>: attaches one photo (image upload or demo sample) to an
/// asset; at most 5 photos per asset (02-rules/assets.md AST-10, X-60, X-61, X-64).
/// </summary>
public static class AddAssetPhoto
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/photos", Handle)
            .WithName(nameof(AddAssetPhoto))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<AssetPhotoResponse>> Handle(
        Guid id,
        IFormFile? file,
        [FromForm, StringLength(AssetsRules.SampleKeyMaxLength)] string? sampleKey,
        AppDbContext db,
        RowLocks locks,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Asset>(id, ct);
        var asset = await db.RequireAsync<Asset>(id, ct);
        var count = await db.Set<StoredFile>()
            .CountAsync(f => f.OwnerKind == FileOwnerKind.AssetImage && f.OwnerId == asset.Id, ct);
        if (count >= AssetsRules.MaxPhotos)
        {
            throw new InvalidRequestException(
                "file",
                $"An asset can have at most {AssetsRules.MaxPhotos} photos."
            );
        }

        var stored = await uploads.AttachAsync(
            file,
            TextInput.Clean(sampleKey),
            FileOwnerKind.AssetImage,
            asset.Id,
            FilePurpose.Picture,
            "file",
            ct
        );
        activity.Record(
            ActivityAction.Updated,
            asset,
            new ActivityDetails([new FieldChange("photoAdded", null, stored.FileName)])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var url = AssetResponse.FileUrl(stored.Id);
        return TypedResults.Created(
            url,
            new AssetPhotoResponse(
                stored.Id,
                stored.FileName,
                stored.ContentType,
                stored.SizeBytes,
                url
            )
        );
    }
}

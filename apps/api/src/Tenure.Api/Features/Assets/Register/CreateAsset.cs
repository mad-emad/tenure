using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>POST /api/v1/assets</c>: creates an Available asset with a Created history entry
/// (02-rules/assets.md AST-10, AST-11).
/// </summary>
public static class CreateAsset
{
    public sealed record Request
    {
        [Required]
        public required Guid AssetCategoryId { get; init; }

        [Required]
        public required Guid AssetTypeId { get; init; }

        [Required, StringLength(Asset.TagMaxLength)]
        public required string Tag
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(Asset.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(Asset.DescriptionMaxLength)]
        public string? Description
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required]
        public required DateOnly? PurchasedOn { get; init; }

        public DateOnly? WarrantyExpiresOn { get; init; }

        [Required]
        public required AssetCondition? Condition { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateAsset))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<AssetResponse>> Handle(
        Request request,
        AppDbContext db,
        OrgClock clock,
        CurrentUser user,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var purchasedOn = request.PurchasedOn!.Value;
        if (
            AssetsRules.ValidateDates(purchasedOn, request.WarrantyExpiresOn, clock.Today) is
            { } bad
        )
        {
            throw new InvalidRequestException(bad.Field, bad.Message);
        }

        var type = await ResolveTypeAsync(db, request, ct);
        var tag = AssetsRules.NormalizeTag(request.Tag);
        if (await db.Set<Asset>().AnyAsync(a => a.Tag == tag, ct))
        {
            throw DomainException.Taken("tag");
        }

        var asset = new Asset(type.Id, tag, request.Name, purchasedOn);
        asset.ChangeDetails(
            type,
            tag,
            request.Name,
            request.Description ?? "",
            purchasedOn,
            request.WarrantyExpiresOn,
            request.Condition!.Value
        );
        db.Add(asset);
        db.Add(
            new AssetHistoryEntry(
                asset.Id,
                AssetHistoryKind.Created,
                clock.Now,
                user.ActorId,
                holderId: null,
                oldValue: null,
                newValue: null,
                note: ""
            )
        );
        activity.Record(ActivityAction.Created, asset);
        await db.SaveChangesAsync(ct);

        var response = await AssetResponse.LoadAsync(db, clock, asset.Id, ct);
        return TypedResults.Created($"/api/v1/assets/{asset.Id}", response!);
    }

    private static async Task<AssetType> ResolveTypeAsync(
        AppDbContext db,
        Request request,
        CancellationToken ct
    )
    {
        var category = await db.RequireReferenceAsync<AssetCategory>(
            request.AssetCategoryId,
            "assetCategoryId",
            ct
        );
        var type = await db.RequireReferenceAsync<AssetType>(
            request.AssetTypeId,
            "assetTypeId",
            ct
        );
        if (type.AssetCategoryId != category.Id)
        {
            throw new InvalidRequestException(
                "assetTypeId",
                "The chosen asset type does not belong to the selected category."
            );
        }

        return type;
    }
}

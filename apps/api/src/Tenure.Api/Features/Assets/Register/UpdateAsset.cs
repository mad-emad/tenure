using System.ComponentModel.DataAnnotations;
using System.Globalization;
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
/// <c>PUT /api/v1/assets/{id}</c>: edits an asset's descriptive fields without ever changing its
/// status or holder; a condition change writes a ConditionChanged history entry
/// (02-rules/assets.md AST-12).
/// </summary>
public static class UpdateAsset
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
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateAsset))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<AssetResponse>> Handle(
        Guid id,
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

        var asset = await db.RequireAsync<Asset>(id, ct);
        var type = await ResolveTypeAsync(db, request, ct);
        var tag = AssetsRules.NormalizeTag(request.Tag);
        if (await db.Set<Asset>().AnyAsync(a => a.Id != id && a.Tag == tag, ct))
        {
            throw DomainException.Taken("tag");
        }

        var changes = Diff(asset, type.Id, tag, request);
        if (changes.Count > 0)
        {
            ApplyChange(db, clock, user, activity, asset, type, tag, request, changes);
            await db.SaveChangesAsync(ct);
        }

        var response = await AssetResponse.LoadAsync(db, clock, asset.Id, ct);
        return TypedResults.Ok(response!);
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

    private static void ApplyChange(
        AppDbContext db,
        OrgClock clock,
        CurrentUser user,
        IActivityLog activity,
        Asset asset,
        AssetType type,
        string tag,
        Request request,
        List<FieldChange> changes
    )
    {
        var condition = request.Condition!.Value;
        var previousCondition = asset.ChangeDetails(
            type,
            tag,
            request.Name,
            request.Description ?? "",
            request.PurchasedOn!.Value,
            request.WarrantyExpiresOn,
            condition
        );
        if (previousCondition != condition)
        {
            db.Add(
                new AssetHistoryEntry(
                    asset.Id,
                    AssetHistoryKind.ConditionChanged,
                    clock.Now,
                    user.ActorId,
                    asset.HolderId,
                    previousCondition.ToString(),
                    condition.ToString(),
                    note: ""
                )
            );
            activity.Record(
                ActivityAction.ConditionChanged,
                asset,
                new ActivityDetails([
                    new FieldChange(
                        "condition",
                        previousCondition.ToString(),
                        condition.ToString()
                    ),
                ])
            );
        }

        activity.Record(ActivityAction.Updated, asset, new ActivityDetails(changes));
    }

    private static List<FieldChange> Diff(Asset asset, Guid typeId, string tag, Request request)
    {
        List<FieldChange> changes = [];
        Compare(changes, "assetTypeId", asset.AssetTypeId.ToString(), typeId.ToString());
        Compare(changes, "tag", asset.Tag, tag);
        Compare(changes, "name", asset.Name, request.Name);
        Compare(changes, "description", asset.Description, request.Description ?? "");
        Compare(
            changes,
            "purchasedOn",
            asset.PurchasedOn.ToString("O", CultureInfo.InvariantCulture),
            request.PurchasedOn!.Value.ToString("O", CultureInfo.InvariantCulture)
        );
        Compare(
            changes,
            "warrantyExpiresOn",
            asset.WarrantyExpiresOn?.ToString("O", CultureInfo.InvariantCulture),
            request.WarrantyExpiresOn?.ToString("O", CultureInfo.InvariantCulture)
        );
        Compare(
            changes,
            "condition",
            asset.Condition.ToString(),
            request.Condition!.Value.ToString()
        );
        return changes;
    }

    private static void Compare(List<FieldChange> changes, string field, string? from, string? to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }
}

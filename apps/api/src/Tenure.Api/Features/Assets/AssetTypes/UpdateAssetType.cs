using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Assets.AssetTypes;

public static class UpdateAssetType
{
    public sealed record Request
    {
        [Required]
        public required Guid AssetCategoryId { get; init; }

        [Required, StringLength(AssetType.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(AssetType.DescriptionMaxLength)]
        public string? Description
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(AssetType.IconMaxLength)]
        public required string Icon
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public TagColor? Color { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateAssetType))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<AssetTypeResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        if (!AssetsRules.Icons.Contains(request.Icon))
        {
            throw new InvalidRequestException("icon", "Choose an icon from the list.");
        }

        var type = await db.RequireAsync<AssetType>(id, ct);
        var category = await db.RequireReferenceAsync<AssetCategory>(
            request.AssetCategoryId,
            "assetCategoryId",
            ct
        );
        var name = request.Name;
        if (
            await db.Set<AssetType>()
                .AnyAsync(t => t.Id != id && t.AssetCategoryId == category.Id && t.Name == name, ct)
        )
        {
            throw DomainException.Taken("name");
        }

        var description = request.Description ?? "";
        var color = request.Color ?? TagColor.Blue;
        List<FieldChange> changes = [];
        Compare(
            changes,
            "assetCategoryId",
            type.AssetCategoryId.ToString(),
            category.Id.ToString()
        );
        Compare(changes, "name", type.Name, name);
        Compare(changes, "description", type.Description, description);
        Compare(changes, "icon", type.Icon, request.Icon);
        Compare(changes, "color", type.Color.ToString(), color.ToString());

        if (changes.Count > 0)
        {
            type.Change(category, name, description, request.Icon, color);
            activity.Record(ActivityAction.Updated, type, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(AssetTypeResponse.From(type, category.Name));
    }

    private static void Compare(List<FieldChange> changes, string field, string from, string to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }
}

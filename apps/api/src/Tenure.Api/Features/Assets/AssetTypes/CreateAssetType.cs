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

public static class CreateAssetType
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
            .MapPost("", Handle)
            .WithName(nameof(CreateAssetType))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<AssetTypeResponse>> Handle(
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

        var category = await db.RequireReferenceAsync<AssetCategory>(
            request.AssetCategoryId,
            "assetCategoryId",
            ct
        );
        var name = request.Name;
        if (
            await db.Set<AssetType>()
                .AnyAsync(t => t.AssetCategoryId == category.Id && t.Name == name, ct)
        )
        {
            throw DomainException.Taken("name");
        }

        var type = new AssetType(category.Id, name, request.Description ?? "");
        type.Change(
            category,
            name,
            request.Description ?? "",
            request.Icon,
            request.Color ?? TagColor.Blue
        );
        db.Add(type);
        activity.Record(ActivityAction.Created, type);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/asset-types/{type.Id}",
            AssetTypeResponse.From(type, category.Name)
        );
    }
}

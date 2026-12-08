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

namespace Tenure.Api.Features.Assets.AssetCategories;

public static class CreateAssetCategory
{
    public sealed record Request
    {
        [Required, StringLength(AssetCategory.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(AssetCategory.DescriptionMaxLength)]
        public string? Description
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateAssetCategory))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<AssetCategoryResponse>> Handle(
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var name = request.Name;
        if (await db.Set<AssetCategory>().AnyAsync(c => c.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var category = new AssetCategory(name, request.Description ?? "");
        db.Add(category);
        activity.Record(ActivityAction.Created, category);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/asset-categories/{category.Id}",
            AssetCategoryResponse.From(category)
        );
    }
}

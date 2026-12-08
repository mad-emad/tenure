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

public static class UpdateAssetCategory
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
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateAssetCategory))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<AssetCategoryResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var category = await db.RequireAsync<AssetCategory>(id, ct);
        var name = request.Name;
        if (await db.Set<AssetCategory>().AnyAsync(c => c.Id != id && c.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var description = request.Description ?? "";
        List<FieldChange> changes = [];
        if (!string.Equals(category.Name, name, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("name", category.Name, name));
        }

        if (!string.Equals(category.Description, description, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("description", category.Description, description));
        }

        if (changes.Count > 0)
        {
            category.Change(name, description);
            activity.Record(ActivityAction.Updated, category, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(AssetCategoryResponse.From(category));
    }
}

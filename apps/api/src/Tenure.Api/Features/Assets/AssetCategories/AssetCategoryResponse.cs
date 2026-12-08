using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.AssetCategories;

public sealed record AssetCategoryResponse(Guid Id, string Name, string Description)
{
    public static AssetCategoryResponse From(AssetCategory category) =>
        new(category.Id, category.Name, category.Description);
}

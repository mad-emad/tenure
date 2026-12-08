using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Assets.AssetTypes;

public sealed record AssetTypeResponse(
    Guid Id,
    Guid AssetCategoryId,
    string CategoryName,
    string Name,
    string Description,
    string Icon,
    TagColor Color
)
{
    public static AssetTypeResponse From(AssetType type, string categoryName) =>
        new(
            type.Id,
            type.AssetCategoryId,
            categoryName,
            type.Name,
            type.Description,
            type.Icon,
            type.Color
        );
}

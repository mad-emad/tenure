using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Assets.Domain;

/// <summary>A kind of asset within a category (03-data-model.md DM-92).</summary>
public sealed class AssetType : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const int IconMaxLength = 50;

    private AssetType() { } // for EF Core

    public AssetType(Guid assetCategoryId, string name, string description)
    {
        Id = Guid.CreateVersion7();
        AssetCategoryId = assetCategoryId;
        Name = name;
        Description = description;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid AssetCategoryId { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string Icon { get; private set; } = "";
    public TagColor Color { get; private set; } = TagColor.Blue;

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public void Change(
        AssetCategory category,
        string name,
        string description,
        string icon,
        TagColor color
    )
    {
        AssetCategoryId = category.Id;
        Name = name;
        Description = description;
        Icon = icon;
        Color = color;
    }
}

using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Assets.Domain;

/// <summary>A top-level grouping of assets (03-data-model.md DM-91).</summary>
public sealed class AssetCategory : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private AssetCategory() { } // for EF Core

    public AssetCategory(string name, string description)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Description = description;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public void Change(string name, string description)
    {
        Name = name;
        Description = description;
    }
}

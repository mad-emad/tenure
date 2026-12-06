using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Assets.Domain;

/// <summary>
/// One physical item the organization owns. A new asset is Available with no holder; it is held
/// exactly when Assigned (03-data-model.md DM-93, DM-94).
/// </summary>
public sealed class Asset : ITenantOwned, IAudited, IHasStatus
{
    public const int TagMaxLength = 50;
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private Asset() { } // for EF Core

    public Asset(Guid assetTypeId, string tag, string name, DateOnly purchasedOn)
    {
        Id = Guid.CreateVersion7();
        AssetTypeId = assetTypeId;
        Tag = tag;
        Name = name;
        PurchasedOn = purchasedOn;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor

    /// <summary>The category is the type's category; it is not stored here.</summary>
    public Guid AssetTypeId { get; private set; }

    /// <summary>The organization's own number on the label, stored trimmed and upper-cased (DM-25).</summary>
    public string Tag { get; private set; } = "";

    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public DateOnly PurchasedOn { get; private set; }
    public DateOnly? WarrantyExpiresOn { get; private set; }
    public AssetCondition Condition { get; private set; } = AssetCondition.New;
    public AssetStatus Status { get; private set; } = AssetStatus.Available;

    /// <summary>The person who holds it now.</summary>
    public Guid? HolderId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}

using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.People.Domain;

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

    /// <summary>Updates descriptive fields without changing status or holder (AST-12).</summary>
    public AssetCondition ChangeDetails(
        AssetType type,
        string tag,
        string name,
        string description,
        DateOnly purchasedOn,
        DateOnly? warrantyExpiresOn,
        AssetCondition condition
    )
    {
        var previousCondition = Condition;
        AssetTypeId = type.Id;
        Tag = tag;
        Name = name;
        Description = description;
        PurchasedOn = purchasedOn;
        WarrantyExpiresOn = warrantyExpiresOn;
        Condition = condition;
        return previousCondition;
    }

    /// <summary>Assigns an Available asset to an active or invited employee (AST-21).</summary>
    public void Assign(Employee holder)
    {
        if (Status != AssetStatus.Available)
        {
            throw DomainException.StateChanged(Status);
        }

        Status = AssetStatus.Assigned;
        HolderId = holder.Id;
    }

    /// <summary>Returns an Assigned asset, optionally updating its condition (AST-22).</summary>
    public (Guid FormerHolderId, AssetCondition PreviousCondition) Return(
        AssetCondition? condition = null
    )
    {
        if (Status != AssetStatus.Assigned || HolderId is not { } former)
        {
            throw DomainException.StateChanged(Status);
        }

        var previousCondition = Condition;
        Status = AssetStatus.Available;
        HolderId = null;
        if (condition is { } next)
        {
            Condition = next;
        }

        return (former, previousCondition);
    }

    /// <summary>Sends an Available or Assigned asset to maintenance, auto-returning if held (AST-23).</summary>
    public (AssetStatus PreviousStatus, Guid? FormerHolderId) SendToMaintenance()
    {
        if (Status is not (AssetStatus.Available or AssetStatus.Assigned))
        {
            throw DomainException.StateChanged(Status);
        }

        var previousStatus = Status;
        var formerHolderId = HolderId;
        Status = AssetStatus.UnderMaintenance;
        HolderId = null;
        return (previousStatus, formerHolderId);
    }

    /// <summary>Returns an asset from maintenance to Available (AST-24).</summary>
    public AssetStatus BackFromMaintenance()
    {
        if (Status != AssetStatus.UnderMaintenance)
        {
            throw DomainException.StateChanged(Status);
        }

        var previousStatus = Status;
        Status = AssetStatus.Available;
        HolderId = null;
        return previousStatus;
    }

    /// <summary>Marks an asset Lost (final), auto-returning if held (AST-25).</summary>
    public (AssetStatus PreviousStatus, Guid? FormerHolderId) MarkLost()
    {
        if (Status is AssetStatus.Lost or AssetStatus.Disposed)
        {
            throw DomainException.StateChanged(Status);
        }

        var previousStatus = Status;
        var formerHolderId = HolderId;
        Status = AssetStatus.Lost;
        HolderId = null;
        return (previousStatus, formerHolderId);
    }

    /// <summary>Marks an asset Disposed (final), auto-returning if held (AST-26).</summary>
    public (AssetStatus PreviousStatus, Guid? FormerHolderId) DisposeAsset()
    {
        if (Status is AssetStatus.Lost or AssetStatus.Disposed)
        {
            throw DomainException.StateChanged(Status);
        }

        var previousStatus = Status;
        var formerHolderId = HolderId;
        Status = AssetStatus.Disposed;
        HolderId = null;
        return (previousStatus, formerHolderId);
    }
}

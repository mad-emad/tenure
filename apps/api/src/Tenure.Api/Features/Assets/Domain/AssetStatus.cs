namespace Tenure.Api.Features.Assets.Domain;

/// <summary>Where an asset is in its life; it has a holder exactly when Assigned (03-data-model.md DM-93, DM-94).</summary>
public enum AssetStatus
{
    Available,
    Assigned,
    UnderMaintenance,
    Disposed,
    Lost,
}

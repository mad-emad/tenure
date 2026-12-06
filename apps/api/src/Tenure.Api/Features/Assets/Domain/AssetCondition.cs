namespace Tenure.Api.Features.Assets.Domain;

/// <summary>The physical condition of an asset (03-data-model.md DM-93).</summary>
public enum AssetCondition
{
    New,
    Good,
    Fair,
    Poor,
    Broken,
}

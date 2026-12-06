namespace Tenure.Api.Features.Assets.Domain;

/// <summary>What an asset history entry records (03-data-model.md DM-95).</summary>
public enum AssetHistoryKind
{
    Created,
    Assigned,
    Returned,
    StatusChanged,
    ConditionChanged,
}

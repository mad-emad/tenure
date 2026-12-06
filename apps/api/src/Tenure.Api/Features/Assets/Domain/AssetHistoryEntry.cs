using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Assets.Domain;

/// <summary>
/// One event in an asset's life, written in the same transaction as the change; removed only
/// with the asset (03-data-model.md DM-95, DM-156).
/// </summary>
public sealed class AssetHistoryEntry : ITenantOwned, IAudited
{
    public const int ValueMaxLength = 32;
    public const int NoteMaxLength = 500;

    private AssetHistoryEntry() { } // for EF Core

    public AssetHistoryEntry(
        Guid assetId,
        AssetHistoryKind kind,
        DateTimeOffset occurredAt,
        Guid? actorId,
        Guid? holderId,
        string? oldValue,
        string? newValue,
        string note
    )
    {
        Id = Guid.CreateVersion7();
        AssetId = assetId;
        Kind = kind;
        OccurredAt = occurredAt;
        ActorId = actorId;
        HolderId = holderId;
        OldValue = oldValue;
        NewValue = newValue;
        Note = note;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid AssetId { get; private set; }
    public AssetHistoryKind Kind { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>Plain id of the person who acted; null for the system.</summary>
    public Guid? ActorId { get; private set; }

    /// <summary>The holder concerned, for an assignment, a return or a status change that returned it.</summary>
    public Guid? HolderId { get; private set; }

    /// <summary>The previous status or condition, by member name.</summary>
    public string? OldValue { get; private set; }

    public string? NewValue { get; private set; }
    public string Note { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}

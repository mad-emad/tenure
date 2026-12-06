using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Common.Notifications;

/// <summary>An in-app message to one person about one record (03-data-model.md DM-140).</summary>
public sealed class Notification : ITenantOwned
{
    public const int TypeMaxLength = 48;
    public const int EntityTypeMaxLength = 64;

    private Notification() { } // for EF Core

    public Notification(
        Guid recipientId,
        NotificationKind type,
        string entityType,
        Guid entityId,
        Guid? actorId,
        string displayValues,
        DateTimeOffset createdAt
    )
    {
        Id = Guid.CreateVersion7();
        RecipientId = recipientId;
        Type = type;
        EntityType = entityType;
        EntityId = entityId;
        ActorId = actorId;
        DisplayValues = displayValues;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid RecipientId { get; private set; }
    public NotificationKind Type { get; private set; }
    public string EntityType { get; private set; } = "";
    public Guid EntityId { get; private set; }
    public Guid? ActorId { get; private set; }

    /// <summary>The display values of NTF-02 as a JSON object (jsonb).</summary>
    public string DisplayValues { get; private set; } = "{}";

    public DateTimeOffset? ReadAt { get; private set; }

    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;
}

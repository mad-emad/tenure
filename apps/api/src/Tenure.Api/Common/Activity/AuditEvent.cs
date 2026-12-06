using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Common.Activity;

/// <summary>
/// One change or decision in the audit trail (03-data-model.md DM-100). Append-only: the save
/// interceptor refuses to modify or delete one (04-security.md ISO-08, SEC-80).
/// </summary>
public sealed class AuditEvent : ITenantOwned
{
    public const int ActorNameMaxLength = 100;
    public const int ActionMaxLength = 64;
    public const int EntityTypeMaxLength = 64;
    public const int EntityLabelMaxLength = 200;
    public const int NoteMaxLength = 2000;
    public const string SystemActorName = "System";

    private AuditEvent() { } // for EF Core

    public AuditEvent(
        DateTimeOffset occurredAt,
        Guid? actorId,
        string actorName,
        string action,
        string entityType,
        Guid entityId,
        string entityLabel,
        string? changes,
        string note
    )
    {
        Id = Guid.CreateVersion7();
        OccurredAt = occurredAt;
        ActorId = actorId;
        ActorName = Cut(actorName, ActorNameMaxLength);
        Action = Cut(action, ActionMaxLength);
        EntityType = Cut(entityType, EntityTypeMaxLength);
        EntityId = entityId;
        EntityLabel = Cut(entityLabel, EntityLabelMaxLength);
        Changes = changes;
        Note = Cut(note, NoteMaxLength);
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public DateTimeOffset OccurredAt { get; private set; }
    public Guid? ActorId { get; private set; }
    public string ActorName { get; private set; } = "";
    public string Action { get; private set; } = "";
    public string EntityType { get; private set; } = "";
    public Guid EntityId { get; private set; }
    public string EntityLabel { get; private set; } = "";

    /// <summary>The <c>[{ field, from, to }]</c> list as JSON (jsonb), or null (DM-100).</summary>
    public string? Changes { get; private set; }

    public string Note { get; private set; } = "";

    private static string Cut(string value, int length) =>
        value.Length <= length ? value : value[..length];
}

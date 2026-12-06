namespace Tenure.Api.Common.Contracts;

/// <summary>The record a notification is about and its display values (02-rules/notifications.md NTF-02).</summary>
public sealed record NotificationTarget(
    string EntityType,
    Guid EntityId,
    IReadOnlyDictionary<string, string>? DisplayValues = null
);

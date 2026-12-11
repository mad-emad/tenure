using System.Text.Json;
using Tenure.Api.Common.Notifications;

namespace Tenure.Api.Features.Notifications;

public sealed record NotificationItem(
    Guid Id,
    NotificationKind Type,
    string EntityType,
    Guid EntityId,
    Guid? ActorId,
    string? ActorName,
    string? ActorPictureUrl,
    IReadOnlyDictionary<string, string> DisplayValues,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt
);

public sealed record NotificationsPageResponse(
    IReadOnlyList<NotificationItem> Items,
    int Total,
    int Page,
    int PageSize,
    int UnreadCount
);

/// <summary>Pure helpers and constants for notifications (02-rules/notifications.md).</summary>
public static class NotificationsRules
{
    public const int DefaultPageSize = 20;

    public static IReadOnlyDictionary<string, string> ParseDisplayValues(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            return parsed is not null
                ? new Dictionary<string, string>(parsed, StringComparer.Ordinal)
                : new Dictionary<string, string>(StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }
}

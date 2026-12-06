using System.Text.Json;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Notifications;

/// <summary>
/// Adds notification rows to the current unit of work; the caller saves them with the change
/// (05-architecture.md API-13, 02-rules/notifications.md NTF-01). The actor is never notified of
/// their own action (NTF-05).
/// </summary>
public sealed class Notifier(AppDbContext db, CurrentUser user, TimeProvider clock) : INotifier
{
    public void Notify(Guid recipientEmployeeId, NotificationKind kind, NotificationTarget target)
    {
        if (user.ActorId == recipientEmployeeId)
        {
            return;
        }

        db.Add(
            new Notification(
                recipientEmployeeId,
                kind,
                target.EntityType,
                target.EntityId,
                user.ActorId,
                JsonSerializer.Serialize(
                    target.DisplayValues ?? new Dictionary<string, string>(StringComparer.Ordinal)
                ),
                clock.GetUtcNow()
            )
        );
    }
}

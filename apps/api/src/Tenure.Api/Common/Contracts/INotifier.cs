using Tenure.Api.Common.Notifications;

namespace Tenure.Api.Common.Contracts;

/// <summary>Adds a notification to the current unit of work; never saves (05-architecture.md API-13).</summary>
public interface INotifier
{
    public void Notify(Guid recipientEmployeeId, NotificationKind kind, NotificationTarget target);
}

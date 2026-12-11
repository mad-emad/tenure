using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Features.Notifications;

/// <summary>Registers Notifications endpoints and demo seed (05-architecture.md API-10).</summary>
public sealed class NotificationsEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services) =>
        services.AddScoped<IDemoSeed, NotificationsDemoSeed>();

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapApiGroup("me/notifications", tag: "notifications");
        ListMyNotifications.Map(group);
        MarkNotificationRead.Map(group);
        MarkAllNotificationsRead.Map(group);
    }
}

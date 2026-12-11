using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Notifications;

/// <summary>
/// <c>POST /api/v1/me/notifications/read-all</c>: mark every unread notification of the signed-in
/// person read (NTF-21, NTF-22).
/// </summary>
public static class MarkAllNotificationsRead
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/read-all", Handle)
            .WithName(nameof(MarkAllNotificationsRead))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        AppDbContext db,
        CurrentUser user,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var unread = await db.Set<Notification>()
            .Where(n => n.RecipientId == user.EmployeeId && n.ReadAt == null)
            .ToListAsync(ct);

        if (unread.Count > 0)
        {
            var now = clock.Now;
            foreach (var notification in unread)
            {
                notification.MarkRead(now);
            }

            await db.SaveChangesAsync(ct);
        }

        return TypedResults.NoContent();
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Notifications;

/// <summary>
/// <c>POST /api/v1/me/notifications/{id}/read</c>: mark one of the signed-in person's notifications
/// read. Idempotent; returns 404 if missing or belonging to someone else (NTF-21, NTF-22).
/// </summary>
public static class MarkNotificationRead
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/read", Handle)
            .WithName(nameof(MarkNotificationRead))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        CurrentUser user,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var notification = await db.Set<Notification>()
            .SingleOrDefaultAsync(n => n.Id == id && n.RecipientId == user.EmployeeId, ct);
        if (notification is null)
        {
            throw new DomainException(CommonErrors.NotFound);
        }

        if (notification.ReadAt is null)
        {
            notification.MarkRead(clock.Now);
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.NoContent();
    }
}

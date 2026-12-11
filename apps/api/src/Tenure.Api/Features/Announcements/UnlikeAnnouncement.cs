using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>DELETE /api/v1/announcements/{id}/like</c>: removes the caller's like on an announcement
/// they can see (ANN-13).
/// </summary>
public static class UnlikeAnnouncement
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/like", Handle)
            .WithName(nameof(UnlikeAnnouncement))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        CurrentUser user,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);

        var like = await db.Set<AnnouncementLike>()
            .SingleOrDefaultAsync(
                l => l.AnnouncementId == id && l.EmployeeId == user.EmployeeId,
                ct
            );
        if (like is not null)
        {
            db.Remove(like);
            activity.Record(ActivityAction.Unliked, announcement);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                // Removed concurrently; idempotent unlike still succeeds.
                db.ChangeTracker.Clear();
            }
        }

        return TypedResults.NoContent();
    }
}

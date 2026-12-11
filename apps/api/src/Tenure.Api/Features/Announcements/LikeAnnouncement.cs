using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>POST /api/v1/announcements/{id}/like</c>: anyone who can see the announcement likes it;
/// repeated or simultaneous clicks leave one like and return the current state (ANN-13).
/// </summary>
public static class LikeAnnouncement
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/like", Handle)
            .WithName(nameof(LikeAnnouncement))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<LikeStateResponse>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        CurrentUser user,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);

        var me = user.EmployeeId;
        var exists = await db.Set<AnnouncementLike>()
            .AnyAsync(l => l.AnnouncementId == id && l.EmployeeId == me, ct);
        if (!exists)
        {
            db.Add(new AnnouncementLike(id, me, clock.Now));
            activity.Record(ActivityAction.Liked, announcement);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException
                        is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
                )
            {
                // Two concurrent clicks on Like: one row exists; return the current state (ANN-13).
                db.ChangeTracker.Clear();
            }
        }

        var count = await db.Set<AnnouncementLike>().CountAsync(l => l.AnnouncementId == id, ct);
        return TypedResults.Ok(new LikeStateResponse(true, count));
    }
}

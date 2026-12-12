using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements.Comments;

/// <summary>
/// <c>POST /api/v1/announcements/{id}/comments/{commentId}/like</c>: anyone who can see the
/// announcement likes a comment; simultaneous clicks leave one like and return current state (ANN-13).
/// </summary>
public static class LikeAnnouncementComment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/comments/{commentId:guid}/like", Handle)
            .WithName(nameof(LikeAnnouncementComment))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<LikeStateResponse>> Handle(
        Guid id,
        Guid commentId,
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
        var comment = await db.Set<AnnouncementComment>()
            .SingleOrDefaultAsync(c => c.Id == commentId && c.AnnouncementId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);

        var me = user.EmployeeId;
        var exists = await db.Set<AnnouncementCommentLike>()
            .AnyAsync(l => l.AnnouncementCommentId == commentId && l.EmployeeId == me, ct);
        if (!exists)
        {
            db.Add(new AnnouncementCommentLike(commentId, me, clock.Now));
            activity.Record(
                ActivityAction.Liked,
                comment,
                announcement.Title,
                AnnouncementsRules.CommentActivityLabel(announcement.Title)
            );
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException
                        is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
                )
            {
                db.ChangeTracker.Clear();
            }
        }

        var count = await db.Set<AnnouncementCommentLike>()
            .CountAsync(l => l.AnnouncementCommentId == commentId, ct);
        return TypedResults.Ok(new LikeStateResponse(true, count));
    }
}

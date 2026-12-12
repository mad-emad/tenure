using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements.Comments;

/// <summary>
/// <c>DELETE /api/v1/announcements/{id}/comments/{commentId}/like</c>: removes the caller's like
/// on a comment of an announcement they can see (ANN-13).
/// </summary>
public static class UnlikeAnnouncementComment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/comments/{commentId:guid}/like", Handle)
            .WithName(nameof(UnlikeAnnouncementComment))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid commentId,
        AppDbContext db,
        Access access,
        CurrentUser user,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);
        var comment = await db.Set<AnnouncementComment>()
            .SingleOrDefaultAsync(c => c.Id == commentId && c.AnnouncementId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);

        var like = await db.Set<AnnouncementCommentLike>()
            .SingleOrDefaultAsync(
                l => l.AnnouncementCommentId == commentId && l.EmployeeId == user.EmployeeId,
                ct
            );
        if (like is not null)
        {
            db.Remove(like);
            activity.Record(
                ActivityAction.Unliked,
                comment,
                announcement.Title,
                AnnouncementsRules.CommentActivityLabel(announcement.Title)
            );
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
            }
        }

        return TypedResults.NoContent();
    }
}

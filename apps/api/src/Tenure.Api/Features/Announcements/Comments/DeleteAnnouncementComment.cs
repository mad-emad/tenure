using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements.Comments;

/// <summary>
/// <c>DELETE /api/v1/announcements/{id}/comments/{commentId}</c>: the comment's author or any
/// Admin deletes it; deleting a top-level comment deletes its replies and all their files
/// (ANN-12, DM-111).
/// </summary>
public static class DeleteAnnouncementComment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/comments/{commentId:guid}", Handle)
            .WithName(nameof(DeleteAnnouncementComment))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid commentId,
        AppDbContext db,
        Access access,
        CurrentUser user,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        // As on every other comment route, someone outside the audience reaches no comment of it
        // (AUTHZ-08, ANN-04); an Admin sees every post.
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);
        var comment = await db.Set<AnnouncementComment>()
            .SingleOrDefaultAsync(c => c.Id == commentId && c.AnnouncementId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        if (!access.IsSelf(comment.AuthorId) && !access.IsAdmin)
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var replyIds = await db.Set<AnnouncementComment>()
            .Where(c => c.ParentCommentId == comment.Id)
            .Select(c => c.Id)
            .ToListAsync(ct);
        List<Guid> allIds = [comment.Id, .. replyIds];

        await uploads.DeleteForOwnersAsync(FileOwnerKind.AnnouncementCommentAttachment, allIds, ct);
        db.Remove(comment);
        activity.Record(
            ActivityAction.Deleted,
            comment,
            announcement.Title,
            AnnouncementsRules.CommentActivityLabel(announcement.Title)
        );
        await uploads.SaveAsync(ct);

        return TypedResults.NoContent();
    }
}

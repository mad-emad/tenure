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
/// <c>DELETE /api/v1/announcements/{id}/comments/{commentId}/attachments/{attachmentId}</c>:
/// the comment's author removes an attachment (ANN-12, DM-111).
/// </summary>
public static class DeleteAnnouncementCommentAttachment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete(
                "/{id:guid}/comments/{commentId:guid}/attachments/{attachmentId:guid}",
                Handle
            )
            .WithName(nameof(DeleteAnnouncementCommentAttachment))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid commentId,
        Guid attachmentId,
        AppDbContext db,
        Access access,
        CurrentUser user,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        // Someone who left the audience no longer edits, attaches to or mentions on the post
        // (AUTHZ-18, ANN-04).
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);
        var comment = await db.Set<AnnouncementComment>()
            .SingleOrDefaultAsync(c => c.Id == commentId && c.AnnouncementId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        if (!access.IsSelf(comment.AuthorId))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var stored = await db.Set<StoredFile>()
            .SingleOrDefaultAsync(
                f =>
                    f.Id == attachmentId
                    && f.OwnerKind == FileOwnerKind.AnnouncementCommentAttachment
                    && f.OwnerId == comment.Id,
                ct
            )
            ?? throw new DomainException(CommonErrors.NotFound);

        uploads.Delete(stored);
        activity.Record(
            ActivityAction.Updated,
            comment,
            new ActivityDetails(
                [new FieldChange("attachmentRemoved", stored.FileName, null)],
                announcement.Title
            ),
            AnnouncementsRules.CommentActivityLabel(announcement.Title)
        );
        await uploads.SaveAsync(ct);

        return TypedResults.NoContent();
    }
}

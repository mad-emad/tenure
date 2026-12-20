using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements.Comments;

/// <summary>
/// <c>POST /api/v1/announcements/{id}/comments/{commentId}/attachments</c>: the comment's author
/// attaches up to 3 files (ANN-10, ANN-12, X-60, X-61, X-64).
/// </summary>
public static class AddAnnouncementCommentAttachment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/comments/{commentId:guid}/attachments", Handle)
            .WithName(nameof(AddAnnouncementCommentAttachment))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<AttachmentResponse>> Handle(
        Guid id,
        Guid commentId,
        IFormFile? file,
        [FromForm, StringLength(AnnouncementAccess.SampleKeyMaxLength)] string? sampleKey,
        AppDbContext db,
        RowLocks locks,
        Access access,
        CurrentUser user,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<AnnouncementComment>(commentId, ct);
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        // Someone who left the audience no longer edits, attaches to or mentions on the post
        // (AUTHZ-08, ANN-04).
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);
        var comment = await db.Set<AnnouncementComment>()
            .SingleOrDefaultAsync(c => c.Id == commentId && c.AnnouncementId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        if (!access.IsSelf(comment.AuthorId))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var count = await db.Set<StoredFile>()
            .CountAsync(
                f =>
                    f.OwnerKind == FileOwnerKind.AnnouncementCommentAttachment
                    && f.OwnerId == commentId,
                ct
            );
        if (count >= AnnouncementsRules.MaxCommentAttachments)
        {
            throw new InvalidRequestException("file", "A comment has at most 3 files.");
        }

        var stored = await uploads.AttachAsync(
            file,
            TextInput.Clean(sampleKey),
            FileOwnerKind.AnnouncementCommentAttachment,
            comment.Id,
            FilePurpose.Document,
            "file",
            ct
        );
        activity.Record(
            ActivityAction.Updated,
            comment,
            new ActivityDetails(
                [new FieldChange("attachmentAdded", null, stored.FileName)],
                announcement.Title
            ),
            AnnouncementsRules.CommentActivityLabel(announcement.Title)
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var url = AnnouncementAccess.FileUrl(stored.Id);
        return TypedResults.Created(
            url,
            new AttachmentResponse(
                stored.Id,
                stored.FileName,
                stored.ContentType,
                stored.SizeBytes,
                url
            )
        );
    }
}

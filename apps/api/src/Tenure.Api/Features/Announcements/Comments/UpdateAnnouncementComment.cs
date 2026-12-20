using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements.Comments;

/// <summary>
/// <c>PUT /api/v1/announcements/{id}/comments/{commentId}</c>: only the comment's author edits
/// it; notifies only newly mentioned people (ANN-12, ANN-20, ANN-21).
/// </summary>
public static class UpdateAnnouncementComment
{
    public sealed record Request
    {
        [Required, StringLength(AnnouncementComment.BodyMaxLength)]
        public required string Body
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}/comments/{commentId:guid}", Handle)
            .WithName(nameof(UpdateAnnouncementComment))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<AnnouncementCommentResponse>> Handle(
        Guid id,
        Guid commentId,
        Request request,
        AppDbContext db,
        Access access,
        CurrentUser user,
        OrgClock clock,
        INotifier notifier,
        IActivityLog activity,
        CancellationToken ct
    )
    {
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

        var previous = comment.Body;
        comment.Change(request.Body);
        await AnnouncementAccess.SyncCommentMentionsAsync(
            db,
            access,
            clock,
            notifier,
            announcement,
            comment,
            ct
        );
        db.Entry(comment).Property(c => c.Body).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            comment,
            new ActivityDetails(
                [new FieldChange("body", previous, request.Body)],
                announcement.Title
            ),
            AnnouncementsRules.CommentActivityLabel(announcement.Title)
        );
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(
            await AnnouncementCommentResponse.LoadOneAsync(db, access, user, comment, ct)
        );
    }
}

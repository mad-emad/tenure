using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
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
/// <c>POST /api/v1/announcements/{id}/comments</c>: anyone who can see an announcement comments
/// or replies one level deep, with validated mentions (ANN-10, ANN-11, ANN-20, ANN-21).
/// </summary>
public static class CreateAnnouncementComment
{
    public sealed record Request
    {
        [Required, StringLength(AnnouncementComment.BodyMaxLength)]
        public required string Body
        {
            get;
            init => field = TextInput.Clean(value);
        }

        /// <summary>Optional top-level comment on this announcement to reply to (ANN-11).</summary>
        public Guid? ParentCommentId { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/comments", Handle)
            .WithName(nameof(CreateAnnouncementComment))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<AnnouncementCommentResponse>> Handle(
        Guid id,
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
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);

        if (request.ParentCommentId is { } parentId)
        {
            var parent = await db.RequireReferenceAsync<AnnouncementComment>(
                parentId,
                "parentCommentId",
                ct
            );
            if (
                !AnnouncementsRules.IsValidReplyParent(
                    announcement.Id,
                    parent.AnnouncementId,
                    parent.ParentCommentId
                )
            )
            {
                throw new InvalidRequestException(
                    "parentCommentId",
                    "Replies can only target a top-level comment on this announcement."
                );
            }
        }

        var comment = new AnnouncementComment(
            announcement.Id,
            request.ParentCommentId,
            user.EmployeeId,
            request.Body
        );
        db.Add(comment);

        await AnnouncementAccess.SyncCommentMentionsAsync(
            db,
            access,
            clock,
            notifier,
            announcement,
            comment,
            ct
        );
        activity.Record(
            ActivityAction.Created,
            comment,
            announcement.Title,
            AnnouncementsRules.CommentActivityLabel(announcement.Title)
        );
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/announcements/{announcement.Id}/comments/{comment.Id}",
            await AnnouncementCommentResponse.LoadOneAsync(db, access, user, comment, ct)
        );
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements.Comments;

/// <summary>
/// <c>GET /api/v1/announcements/{id}/comments</c>: top-level comments oldest first, 20 per page
/// by default, each carrying its replies oldest first (ANN-14). With <c>commentId</c>, the page
/// that holds that comment or reply, so a mention opens where the comment is (NTF kinds table,
/// <c>MentionedInAnnouncement</c>).
/// </summary>
public static class ListAnnouncementComments
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}/comments", Handle)
            .WithName(nameof(ListAnnouncementComments))
            .WithDescription(
                "`commentId` returns the page holding that comment or reply instead of `page`; a comment that no longer exists is ignored."
            )
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<AnnouncementCommentResponse>>> Handle(
        Guid id,
        [AsParameters] PageOnlyQuery paging,
        Guid? commentId,
        AppDbContext db,
        Access access,
        CurrentUser user,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);

        var topLevel = db.Set<AnnouncementComment>()
            .AsNoTracking()
            .Where(c => c.AnnouncementId == id && c.ParentCommentId == null);
        var effective = paging.ToPagedRequest(AnnouncementsRules.DefaultCommentPageSize);
        if (
            commentId is { } target
            && await PageOfAsync(db, topLevel, id, target, effective, ct) is { } at
        )
        {
            effective = effective with { Page = at };
        }

        var page = await topLevel
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .ToPagedResponseAsync(effective, ct);

        var items = await AnnouncementCommentResponse.LoadBatchAsync(
            db,
            access,
            user,
            page.Items,
            includeReplies: true,
            ct
        );
        return TypedResults.Ok(
            new PagedResponse<AnnouncementCommentResponse>(
                items,
                page.Total,
                page.Page,
                page.PageSize
            )
        );
    }

    // The page of the thread the comment sits in: its own for a top-level comment, its parent's
    // for a reply, counted in the list's order (created, then id).
    private static async Task<int?> PageOfAsync(
        AppDbContext db,
        IQueryable<AnnouncementComment> topLevel,
        Guid announcementId,
        Guid commentId,
        PagedRequest paging,
        CancellationToken ct
    )
    {
        var comment = await db.Set<AnnouncementComment>()
            .AsNoTracking()
            .Where(c => c.Id == commentId && c.AnnouncementId == announcementId)
            .Select(c => new { c.ParentCommentId })
            .SingleOrDefaultAsync(ct);
        if (comment is null)
        {
            return null;
        }

        var threadId = comment.ParentCommentId ?? commentId;
        var postedAt = await topLevel
            .Where(c => c.Id == threadId)
            .Select(c => c.CreatedAt)
            .SingleAsync(ct);
        var before = await topLevel.CountAsync(c => c.CreatedAt < postedAt, ct);
        var sameInstant = await topLevel
            .Where(c => c.CreatedAt == postedAt)
            .OrderBy(c => c.Id)
            .Select(c => c.Id)
            .ToListAsync(ct);
        return AnnouncementsRules.PageOf(before + sameInstant.IndexOf(threadId), paging.Size);
    }
}

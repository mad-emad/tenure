using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements.Comments;

/// <summary>
/// <c>GET /api/v1/announcements/{id}/comments</c>: top-level comments oldest first, 20 per page
/// by default, each carrying its replies oldest first (ANN-14).
/// </summary>
public static class ListAnnouncementComments
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}/comments", Handle)
            .WithName(nameof(ListAnnouncementComments))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<AnnouncementCommentResponse>>> Handle(
        Guid id,
        [AsParameters] PageOnlyQuery paging,
        AppDbContext db,
        Access access,
        CurrentUser user,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);

        var effective = paging.ToPagedRequest(AnnouncementsRules.DefaultCommentPageSize);
        var page = await db.Set<AnnouncementComment>()
            .AsNoTracking()
            .Where(c => c.AnnouncementId == id && c.ParentCommentId == null)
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
}

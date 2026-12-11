using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements.Comments;

/// <summary>
/// <c>GET /api/v1/announcements/{id}/comments/{commentId}/likes</c>: who liked a comment;
/// visible to anyone who can see the announcement (ANN-13).
/// </summary>
public static class ListAnnouncementCommentLikes
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}/comments/{commentId:guid}/likes", Handle)
            .WithName(nameof(ListAnnouncementCommentLikes))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<LikerItem>>> Handle(
        Guid id,
        Guid commentId,
        [AsParameters] PageOnlyQuery paging,
        AppDbContext db,
        Access access,
        CurrentUser user,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);
        var exists = await db.Set<AnnouncementComment>()
            .AnyAsync(c => c.Id == commentId && c.AnnouncementId == id, ct);
        if (!exists)
        {
            throw new DomainException(CommonErrors.NotFound);
        }

        var page = await (
            from l in db.Set<AnnouncementCommentLike>().AsNoTracking()
            join e in db.Set<Employee>().AsNoTracking() on l.EmployeeId equals e.Id
            where l.AnnouncementCommentId == commentId
            orderby l.CreatedAt descending, l.EmployeeId descending
            select new
            {
                l.EmployeeId,
                e.Name,
                e.JobTitle,
                l.CreatedAt,
                PictureFileId = db.Set<StoredFile>()
                    .Where(f => f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == e.Id)
                    .Select(f => (Guid?)f.Id)
                    .FirstOrDefault(),
            }
        ).ToPagedResponseAsync(paging.ToPagedRequest(PagedRequest.DefaultPageSize), ct);

        var items = page
            .Items.Select(x => new LikerItem(
                x.EmployeeId,
                x.Name,
                x.JobTitle,
                x.PictureFileId is { } pic ? AnnouncementAccess.FileUrl(pic) : null,
                x.CreatedAt
            ))
            .ToList();

        return TypedResults.Ok(
            new PagedResponse<LikerItem>(items, page.Total, page.Page, page.PageSize)
        );
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>GET /api/v1/announcements/{id}/likes</c>: who liked an announcement; visible to anyone who
/// can see the announcement (ANN-13).
/// </summary>
public static class ListAnnouncementLikes
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}/likes", Handle)
            .WithName(nameof(ListAnnouncementLikes))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<LikerItem>>> Handle(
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

        var page = await (
            from l in db.Set<AnnouncementLike>().AsNoTracking()
            join e in db.Set<Employee>().AsNoTracking() on l.EmployeeId equals e.Id
            where l.AnnouncementId == id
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

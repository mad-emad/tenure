using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>GET /api/v1/announcements/{id}/mentionable</c>: people who can see this announcement, for
/// its comment mention picker (ANN-04, ANN-20).
/// </summary>
public static class ListAnnouncementMentionable
{
    public sealed record Query
    {
        [StringLength(PagedRequest.MaxSearchLength)]
        public string? Q
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Range(1, 50)]
        public int? Limit { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}/mentionable", Handle)
            .WithName(nameof(ListAnnouncementMentionable))
            .WithDescription("`q` searches the person's name and job title.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<IReadOnlyList<MentionablePerson>>> Handle(
        Guid id,
        [AsParameters] Query query,
        AppDbContext db,
        Access access,
        CurrentUser user,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        await AnnouncementAccess.EnsureCanSeeAsync(db, access, user, announcement, ct);

        var mentionable = await AnnouncementAccess.MentionableQueryAsync(
            db,
            access,
            clock,
            announcement.AudienceScope,
            announcement.AudienceIds,
            announcement.AuthorId,
            ct
        );
        var limit = query.Limit ?? 15;
        var rows = await mentionable
            .WhereSearch(query.Q, e => e.Name, e => e.JobTitle)
            .OrderBy(e => e.Name)
            .ThenBy(e => e.Id)
            .Take(limit)
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.JobTitle,
                PictureFileId = db.Set<StoredFile>()
                    .Where(f => f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == e.Id)
                    .Select(f => (Guid?)f.Id)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        IReadOnlyList<MentionablePerson> result =
        [
            .. rows.Select(r => new MentionablePerson(
                r.Id,
                r.Name,
                r.JobTitle,
                r.PictureFileId is { } pic ? AnnouncementAccess.FileUrl(pic) : null
            )),
        ];
        return TypedResults.Ok(result);
    }
}

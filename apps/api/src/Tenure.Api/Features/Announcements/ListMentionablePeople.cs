using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>GET /api/v1/announcements/mentionable</c>: people who can see a draft announcement with the
/// chosen audience, for the composer's mention picker (ANN-20).
/// </summary>
public static class ListMentionablePeople
{
    public sealed record Query
    {
        public AudienceScope Scope { get; init; } = AudienceScope.Everyone;

        [MaxLength(AnnouncementsRules.MaxAudienceIds)]
        public Guid[]? AudienceIds { get; init; }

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
            .MapGet("/mentionable", Handle)
            .WithName(nameof(ListMentionablePeople))
            .WithDescription("`q` searches the person's name and job title.")
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<IReadOnlyList<MentionablePerson>>> Handle(
        [AsParameters] Query query,
        AppDbContext db,
        Access access,
        CurrentUser user,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var ids = (query.AudienceIds ?? []).Distinct().ToArray();
        var mentionable = await AnnouncementAccess.MentionableQueryAsync(
            db,
            access,
            clock,
            query.Scope,
            ids,
            user.EmployeeId,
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

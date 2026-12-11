using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>GET /api/v1/announcements</c>: the feed of announcements the reader can see (ANN-04, ANN-09),
/// newest first, 10 per page by default, searchable by title and body.
/// </summary>
public static class ListAnnouncements
{
    public sealed record Item(
        Guid Id,
        string Title,
        string Body,
        Guid AuthorId,
        string AuthorName,
        string AuthorJobTitle,
        string? AuthorPictureUrl,
        AudienceScope AudienceScope,
        IReadOnlyList<AudienceMember> Audience,
        IReadOnlyList<MentionedPerson> Mentions,
        int AttachmentCount,
        DateTimeOffset CreatedAt,
        DateTimeOffset? EditedAt,
        int LikeCount,
        bool LikedByMe,
        int CommentCount,
        AnnouncementCapabilities Can
    );

    private static readonly SortKeys<Announcement> Sorts = new("-createdAt")
    {
        ["createdAt"] = a => a.CreatedAt,
        ["title"] = a => a.Title,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListAnnouncements))
            .WithDescription(
                "`q` searches the title and body. Sort by `createdAt` or `title` (default `-createdAt`)."
            )
            .RequireAuthorization(Policies.SignedIn);

    private sealed record Row(
        Guid Id,
        string Title,
        string Body,
        Guid AuthorId,
        AudienceScope AudienceScope,
        Guid[] AudienceIds,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        Guid? UpdatedBy
    );

    private sealed record AudienceLookups(
        Dictionary<Guid, string> Companies,
        Dictionary<Guid, string> Departments,
        Dictionary<Guid, string> Employees
    )
    {
        public IReadOnlyList<AudienceMember> Resolve(AudienceScope scope, Guid[] targetIds)
        {
            var lookup = scope switch
            {
                AudienceScope.Company => Companies,
                AudienceScope.Department => Departments,
                AudienceScope.Employees => Employees,
                _ => null,
            };
            if (lookup is null || targetIds.Length == 0)
            {
                return [];
            }

            return
            [
                .. targetIds
                    .Where(lookup.ContainsKey)
                    .Select(id => new AudienceMember(id, lookup[id]))
                    .OrderBy(m => m.Name, StringComparer.Ordinal),
            ];
        }
    }

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        Access access,
        CurrentUser user,
        CancellationToken ct
    )
    {
        var effective = paging with
        {
            PageSize = paging.PageSize ?? AnnouncementsRules.DefaultFeedPageSize,
        };
        var visible = await AnnouncementAccess.VisibleQueryAsync(db, access, user, ct);
        var page = await visible
            .AsNoTracking()
            .WhereSearch(effective.Q, a => a.Title, a => a.Body)
            .SortBy(effective.Sort, Sorts)
            .Select(a => new Row(
                a.Id,
                a.Title,
                a.Body,
                a.AuthorId,
                a.AudienceScope,
                a.AudienceIds,
                a.CreatedAt,
                a.UpdatedAt,
                a.UpdatedBy
            ))
            .ToPagedResponseAsync(effective, ct);

        if (page.Items.Count == 0)
        {
            return TypedResults.Ok(
                new PagedResponse<Item>([], page.Total, page.Page, page.PageSize)
            );
        }

        var items = await HydrateAsync(db, page.Items, user.EmployeeId, access.IsAdmin, ct);
        return TypedResults.Ok(
            new PagedResponse<Item>(items, page.Total, page.Page, page.PageSize)
        );
    }

    private static async Task<List<Item>> HydrateAsync(
        AppDbContext db,
        IReadOnlyList<Row> rows,
        Guid me,
        bool isAdmin,
        CancellationToken ct
    )
    {
        var ids = rows.Select(a => a.Id).ToList();
        var authors = await AnnouncementResponse.LoadAuthorsAsync(
            db,
            rows.Select(a => a.AuthorId).Distinct().ToList(),
            ct
        );
        var likeCounts = await db.Set<AnnouncementLike>()
            .AsNoTracking()
            .Where(l => ids.Contains(l.AnnouncementId))
            .GroupBy(l => l.AnnouncementId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);
        var likedByMe = await db.Set<AnnouncementLike>()
            .AsNoTracking()
            .Where(l => ids.Contains(l.AnnouncementId) && l.EmployeeId == me)
            .Select(l => l.AnnouncementId)
            .ToHashSetAsync(ct);
        var commentCounts = await db.Set<AnnouncementComment>()
            .AsNoTracking()
            .Where(c => ids.Contains(c.AnnouncementId))
            .GroupBy(c => c.AnnouncementId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);
        var attachmentCounts = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f =>
                f.OwnerKind == FileOwnerKind.AnnouncementAttachment && ids.Contains(f.OwnerId)
            )
            .GroupBy(f => f.OwnerId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);
        var mentionsByPost = await LoadMentionsAsync(db, ids, ct);
        var audience = await LoadAudienceLookupsAsync(db, rows, ct);

        return
        [
            .. rows.Select(a =>
                ToItem(
                    a,
                    authors[a.AuthorId],
                    audience,
                    mentionsByPost,
                    attachmentCounts,
                    likeCounts,
                    likedByMe,
                    commentCounts,
                    me,
                    isAdmin
                )
            ),
        ];
    }

    private static Item ToItem(
        Row a,
        AnnouncementResponse.AuthorInfo author,
        AudienceLookups audience,
        Dictionary<Guid, IReadOnlyList<MentionedPerson>> mentionsByPost,
        Dictionary<Guid, int> attachmentCounts,
        Dictionary<Guid, int> likeCounts,
        HashSet<Guid> likedByMe,
        Dictionary<Guid, int> commentCounts,
        Guid me,
        bool isAdmin
    ) =>
        new(
            a.Id,
            a.Title,
            a.Body,
            a.AuthorId,
            author.Name,
            author.JobTitle,
            author.PictureUrl,
            a.AudienceScope,
            audience.Resolve(a.AudienceScope, a.AudienceIds),
            mentionsByPost.GetValueOrDefault(a.Id) ?? [],
            attachmentCounts.GetValueOrDefault(a.Id),
            a.CreatedAt,
            AnnouncementResponse.EditedAtOf(a.CreatedAt, a.UpdatedAt, a.UpdatedBy),
            likeCounts.GetValueOrDefault(a.Id),
            likedByMe.Contains(a.Id),
            commentCounts.GetValueOrDefault(a.Id),
            new AnnouncementCapabilities(
                AnnouncementsRules.CanEdit(a.AuthorId, me),
                AnnouncementsRules.CanDelete(a.AuthorId, me, isAdmin)
            )
        );

    private static async Task<Dictionary<Guid, IReadOnlyList<MentionedPerson>>> LoadMentionsAsync(
        AppDbContext db,
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    )
    {
        var mentionRows = await (
            from m in db.Set<AnnouncementMention>().AsNoTracking()
            join e in db.Set<Employee>().AsNoTracking() on m.EmployeeId equals e.Id
            where ids.Contains(m.AnnouncementId)
            orderby e.Name
            select new
            {
                m.AnnouncementId,
                m.EmployeeId,
                e.Name,
            }
        ).ToListAsync(ct);

        return mentionRows
            .GroupBy(m => m.AnnouncementId)
            .ToDictionary(
                g => g.Key,
                g =>
                    (IReadOnlyList<MentionedPerson>)
                        [.. g.Select(x => new MentionedPerson(x.EmployeeId, x.Name))]
            );
    }

    private static async Task<AudienceLookups> LoadAudienceLookupsAsync(
        AppDbContext db,
        IReadOnlyList<Row> rows,
        CancellationToken ct
    )
    {
        var companyIds = TargetIds(rows, AudienceScope.Company);
        var departmentIds = TargetIds(rows, AudienceScope.Department);
        var employeeIds = TargetIds(rows, AudienceScope.Employees);

        var companies =
            companyIds.Count > 0
                ? await db.Set<Company>()
                    .AsNoTracking()
                    .Where(c => companyIds.Contains(c.Id))
                    .ToDictionaryAsync(c => c.Id, c => c.Name, ct)
                : [];
        var departments =
            departmentIds.Count > 0
                ? await db.Set<Department>()
                    .AsNoTracking()
                    .Where(d => departmentIds.Contains(d.Id))
                    .ToDictionaryAsync(d => d.Id, d => d.Name, ct)
                : [];
        var employees =
            employeeIds.Count > 0
                ? await db.Set<Employee>()
                    .AsNoTracking()
                    .Where(e => employeeIds.Contains(e.Id))
                    .ToDictionaryAsync(e => e.Id, e => e.Name, ct)
                : [];

        return new AudienceLookups(companies, departments, employees);
    }

    private static List<Guid> TargetIds(IReadOnlyList<Row> rows, AudienceScope scope) =>
        [.. rows.Where(a => a.AudienceScope == scope).SelectMany(a => a.AudienceIds).Distinct()];
}

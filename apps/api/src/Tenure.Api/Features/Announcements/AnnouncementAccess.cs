using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// Live audience evaluation, mention validation/sync, and projection helpers for announcements
/// and their comments (ANN-03, ANN-04, ANN-06, ANN-20, ANN-21).
/// </summary>
public static class AnnouncementAccess
{
    public const int SampleKeyMaxLength = 100;

    public static string FileUrl(Guid fileId) => $"/api/v1/files/{fileId}";

    /// <summary>Query of announcements the signed-in reader can see right now (ANN-04).</summary>
    public static async Task<IQueryable<Announcement>> VisibleQueryAsync(
        AppDbContext db,
        Access access,
        CurrentUser user,
        CancellationToken ct
    )
    {
        if (access.IsAdmin)
        {
            return db.Set<Announcement>();
        }

        var me = user.EmployeeId;
        var reader = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.Id == me)
            .Select(e => new { e.CompanyId, e.DepartmentId })
            .SingleOrDefaultAsync(ct);
        if (reader is null)
        {
            return db.Set<Announcement>().Where(_ => false);
        }

        var companyId = reader.CompanyId;
        var departmentId = reader.DepartmentId;
        return db.Set<Announcement>()
            .Where(a =>
                a.AuthorId == me
                || a.AudienceScope == AudienceScope.Everyone
                || (a.AudienceScope == AudienceScope.Company && a.AudienceIds.Contains(companyId))
                || (
                    departmentId != null
                    && a.AudienceScope == AudienceScope.Department
                    && a.AudienceIds.Contains(departmentId.Value)
                )
                || (a.AudienceScope == AudienceScope.Employees && a.AudienceIds.Contains(me))
            );
    }

    public static async Task<bool> CanSeeAsync(
        AppDbContext db,
        Access access,
        CurrentUser user,
        Announcement announcement,
        CancellationToken ct
    )
    {
        if (access.IsAdmin || announcement.AuthorId == user.EmployeeId)
        {
            return true;
        }

        var reader = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.Id == user.EmployeeId)
            .Select(e => new { e.CompanyId, e.DepartmentId })
            .SingleOrDefaultAsync(ct);
        return reader is not null
            && AnnouncementsRules.CanSee(
                announcement.AudienceScope,
                announcement.AudienceIds,
                announcement.AuthorId,
                user.EmployeeId,
                reader.CompanyId,
                reader.DepartmentId,
                readerIsAdmin: false
            );
    }

    public static async Task EnsureCanSeeAsync(
        AppDbContext db,
        Access access,
        CurrentUser user,
        Announcement announcement,
        CancellationToken ct
    )
    {
        if (!await CanSeeAsync(db, access, user, announcement, ct))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }
    }

    /// <summary>Validates and resolves every audience id inside the organization (ANN-03, DM-160).</summary>
    public static async Task<Guid[]> ResolveAudienceAsync(
        AppDbContext db,
        AudienceScope scope,
        IReadOnlyList<Guid>? rawIds,
        CancellationToken ct
    )
    {
        var ids = (rawIds ?? []).Distinct().ToArray();
        if (!AnnouncementsRules.IsValidAudience(scope, ids))
        {
            throw new InvalidRequestException(
                "audienceIds",
                scope == AudienceScope.Everyone
                    ? "Everyone takes no audience list."
                    : "Choose at least one item for the audience."
            );
        }

        switch (scope)
        {
            case AudienceScope.Company:
                await db.RequireReferencesAsync<Company>(ids, "audienceIds", ct);
                break;
            case AudienceScope.Department:
                await db.RequireReferencesAsync<Department>(ids, "audienceIds", ct);
                break;
            case AudienceScope.Employees:
                await db.RequireReferencesAsync<Employee>(ids, "audienceIds", ct);
                break;
        }

        return ids;
    }

    /// <summary>Employees whose employment has not ended who belong to the announcement's audience (ANN-06).</summary>
    public static async Task<IReadOnlyList<Guid>> AudienceRecipientsAsync(
        AppDbContext db,
        OrgClock clock,
        AudienceScope scope,
        Guid[] audienceIds,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var employed = db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.EndDate == null || e.EndDate >= today);
        return scope switch
        {
            AudienceScope.Everyone => await employed.Select(e => e.Id).ToListAsync(ct),
            AudienceScope.Company => await employed
                .Where(e => audienceIds.Contains(e.CompanyId))
                .Select(e => e.Id)
                .ToListAsync(ct),
            AudienceScope.Department => await employed
                .Where(e => e.DepartmentId != null && audienceIds.Contains(e.DepartmentId.Value))
                .Select(e => e.Id)
                .ToListAsync(ct),
            AudienceScope.Employees => await employed
                .Where(e => audienceIds.Contains(e.Id))
                .Select(e => e.Id)
                .ToListAsync(ct),
            _ => [],
        };
    }

    /// <summary>
    /// Employed people who can see an announcement with the given audience and author (ANN-04,
    /// ANN-20): the audience, the author, and every active Admin.
    /// </summary>
    public static async Task<IQueryable<Employee>> MentionableQueryAsync(
        AppDbContext db,
        Access access,
        OrgClock clock,
        AudienceScope scope,
        Guid[] audienceIds,
        Guid authorId,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var employed = db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.EndDate == null || e.EndDate >= today);
        if (scope == AudienceScope.Everyone)
        {
            return employed;
        }

        // EligibleDecidersAsync(Loan, Guid.Empty) returns every active, non-ended Admin via Access (AUTHZ-07).
        var adminIds = await access.EligibleDecidersAsync(DecisionKind.Loan, Guid.Empty, ct);
        return scope switch
        {
            AudienceScope.Company => employed.Where(e =>
                e.Id == authorId || adminIds.Contains(e.Id) || audienceIds.Contains(e.CompanyId)
            ),
            AudienceScope.Department => employed.Where(e =>
                e.Id == authorId
                || adminIds.Contains(e.Id)
                || (e.DepartmentId != null && audienceIds.Contains(e.DepartmentId.Value))
            ),
            AudienceScope.Employees => employed.Where(e =>
                e.Id == authorId || adminIds.Contains(e.Id) || audienceIds.Contains(e.Id)
            ),
            _ => employed.Where(_ => false),
        };
    }

    /// <summary>
    /// Validates and synchronizes announcement mentions, notifying newly mentioned people other
    /// than the author (ANN-20, ANN-21).
    /// </summary>
    public static async Task SyncAnnouncementMentionsAsync(
        AppDbContext db,
        Access access,
        OrgClock clock,
        INotifier notifier,
        Announcement announcement,
        CancellationToken ct
    )
    {
        var mentioned = await ResolveMentionsAsync(
            db,
            access,
            clock,
            announcement.Body,
            announcement.AudienceScope,
            announcement.AudienceIds,
            announcement.AuthorId,
            ct
        );
        var existing = await db.Set<AnnouncementMention>()
            .Where(m => m.AnnouncementId == announcement.Id)
            .ToListAsync(ct);
        db.RemoveRange(existing.Where(m => !mentioned.Contains(m.EmployeeId)));

        var now = clock.Now;
        var target = new NotificationTarget(
            nameof(Announcement),
            announcement.Id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["title"] = announcement.Title,
            }
        );
        foreach (var id in mentioned.Where(id => existing.TrueForAll(m => m.EmployeeId != id)))
        {
            db.Add(new AnnouncementMention(announcement.Id, id, now));
            if (id != announcement.AuthorId)
            {
                notifier.Notify(id, NotificationKind.MentionedInAnnouncement, target);
            }
        }
    }

    /// <summary>
    /// Validates and synchronizes comment mentions, notifying newly mentioned people other than
    /// the comment author with the announcement and commentId (ANN-20, ANN-21, NTF-02).
    /// </summary>
    public static async Task SyncCommentMentionsAsync(
        AppDbContext db,
        Access access,
        OrgClock clock,
        INotifier notifier,
        Announcement announcement,
        AnnouncementComment comment,
        CancellationToken ct
    )
    {
        var mentioned = await ResolveMentionsAsync(
            db,
            access,
            clock,
            comment.Body,
            announcement.AudienceScope,
            announcement.AudienceIds,
            announcement.AuthorId,
            ct
        );
        var existing = await db.Set<AnnouncementCommentMention>()
            .Where(m => m.AnnouncementCommentId == comment.Id)
            .ToListAsync(ct);
        db.RemoveRange(existing.Where(m => !mentioned.Contains(m.EmployeeId)));

        var now = clock.Now;
        var target = new NotificationTarget(
            nameof(Announcement),
            announcement.Id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["title"] = announcement.Title,
                ["commentId"] = comment.Id.ToString(),
            }
        );
        foreach (var id in mentioned.Where(id => existing.TrueForAll(m => m.EmployeeId != id)))
        {
            db.Add(new AnnouncementCommentMention(comment.Id, id, now));
            if (id != comment.AuthorId)
            {
                notifier.Notify(id, NotificationKind.MentionedInAnnouncement, target);
            }
        }
    }

    /// <summary>Resolves audience IDs to their display names for responses.</summary>
    public static async Task<IReadOnlyList<AudienceMember>> AudienceMembersAsync(
        AppDbContext db,
        AudienceScope scope,
        Guid[] audienceIds,
        CancellationToken ct
    )
    {
        if (scope == AudienceScope.Everyone || audienceIds.Length == 0)
        {
            return [];
        }

        return scope switch
        {
            AudienceScope.Company => await db.Set<Company>()
                .AsNoTracking()
                .Where(c => audienceIds.Contains(c.Id))
                .OrderBy(c => c.Name)
                .Select(c => new AudienceMember(c.Id, c.Name))
                .ToListAsync(ct),
            AudienceScope.Department => await db.Set<Department>()
                .AsNoTracking()
                .Where(d => audienceIds.Contains(d.Id))
                .OrderBy(d => d.Name)
                .Select(d => new AudienceMember(d.Id, d.Name))
                .ToListAsync(ct),
            AudienceScope.Employees => await db.Set<Employee>()
                .AsNoTracking()
                .Where(e => audienceIds.Contains(e.Id))
                .OrderBy(e => e.Name)
                .Select(e => new AudienceMember(e.Id, e.Name))
                .ToListAsync(ct),
            _ => [],
        };
    }

    public static async Task<IReadOnlyList<AttachmentResponse>> AttachmentsAsync(
        AppDbContext db,
        FileOwnerKind kind,
        Guid ownerId,
        CancellationToken ct
    )
    {
        var files = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == kind && f.OwnerId == ownerId)
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.Id)
            .Select(f => new
            {
                f.Id,
                f.FileName,
                f.ContentType,
                f.SizeBytes,
            })
            .ToListAsync(ct);
        return
        [
            .. files.Select(f => new AttachmentResponse(
                f.Id,
                f.FileName,
                f.ContentType,
                f.SizeBytes,
                FileUrl(f.Id)
            )),
        ];
    }

    private static async Task<IReadOnlyList<Guid>> ResolveMentionsAsync(
        AppDbContext db,
        Access access,
        OrgClock clock,
        string body,
        AudienceScope scope,
        Guid[] audienceIds,
        Guid authorId,
        CancellationToken ct
    )
    {
        var mentioned = Mentions.IdsIn(body);
        if (mentioned.Count == 0)
        {
            return [];
        }

        var mentionable = await MentionableQueryAsync(
            db,
            access,
            clock,
            scope,
            audienceIds,
            authorId,
            ct
        );
        var allowed = await mentionable
            .Where(e => mentioned.Contains(e.Id))
            .Select(e => e.Id)
            .ToListAsync(ct);
        if (allowed.Count != mentioned.Count)
        {
            throw new InvalidRequestException(
                "body",
                "You can only mention people who can see this announcement."
            );
        }

        return mentioned;
    }
}

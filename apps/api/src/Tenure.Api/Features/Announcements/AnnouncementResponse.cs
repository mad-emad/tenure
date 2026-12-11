using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements;

public sealed record AttachmentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Url
);

public sealed record AudienceMember(Guid Id, string Name);

public sealed record MentionedPerson(Guid Id, string Name);

public sealed record AnnouncementCapabilities(bool Edit, bool Delete);

public sealed record LikeStateResponse(bool Liked, int LikeCount);

public sealed record LikerItem(
    Guid EmployeeId,
    string Name,
    string JobTitle,
    string? PictureUrl,
    DateTimeOffset LikedAt
);

public sealed record MentionablePerson(Guid Id, string Name, string JobTitle, string? PictureUrl);

public sealed record AnnouncementResponse(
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
    IReadOnlyList<AttachmentResponse> Attachments,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    int LikeCount,
    bool LikedByMe,
    int CommentCount,
    AnnouncementCapabilities Can
)
{
    public static async Task<AnnouncementResponse> LoadAsync(
        AppDbContext db,
        Access access,
        CurrentUser user,
        Announcement announcement,
        CancellationToken ct
    )
    {
        var me = user.EmployeeId;
        var author = await LoadAuthorAsync(db, announcement.AuthorId, ct);
        var audience = await AnnouncementAccess.AudienceMembersAsync(
            db,
            announcement.AudienceScope,
            announcement.AudienceIds,
            ct
        );
        var mentions = await LoadMentionsAsync(db, announcement.Id, ct);
        var attachments = await AnnouncementAccess.AttachmentsAsync(
            db,
            FileOwnerKind.AnnouncementAttachment,
            announcement.Id,
            ct
        );
        var likeCount = await db.Set<AnnouncementLike>()
            .CountAsync(l => l.AnnouncementId == announcement.Id, ct);
        var likedByMe = await db.Set<AnnouncementLike>()
            .AnyAsync(l => l.AnnouncementId == announcement.Id && l.EmployeeId == me, ct);
        var commentCount = await db.Set<AnnouncementComment>()
            .CountAsync(c => c.AnnouncementId == announcement.Id, ct);

        return new AnnouncementResponse(
            announcement.Id,
            announcement.Title,
            announcement.Body,
            announcement.AuthorId,
            author.Name,
            author.JobTitle,
            author.PictureUrl,
            announcement.AudienceScope,
            audience,
            mentions,
            attachments,
            announcement.CreatedAt,
            EditedAtOf(announcement.CreatedAt, announcement.UpdatedAt, announcement.UpdatedBy),
            likeCount,
            likedByMe,
            commentCount,
            new AnnouncementCapabilities(
                AnnouncementsRules.CanEdit(announcement.AuthorId, me),
                AnnouncementsRules.CanDelete(announcement.AuthorId, me, access.IsAdmin)
            )
        );
    }

    internal static DateTimeOffset? EditedAtOf(
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        Guid? updatedBy
    ) => updatedAt > createdAt && updatedBy is not null ? updatedAt : null;

    internal sealed record AuthorInfo(string Name, string JobTitle, string? PictureUrl);

    internal static async Task<AuthorInfo> LoadAuthorAsync(
        AppDbContext db,
        Guid authorId,
        CancellationToken ct
    )
    {
        var row = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.Id == authorId)
            .Select(e => new
            {
                e.Name,
                e.JobTitle,
                PictureFileId = db.Set<StoredFile>()
                    .Where(f => f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == e.Id)
                    .Select(f => (Guid?)f.Id)
                    .FirstOrDefault(),
            })
            .SingleAsync(ct);

        return new AuthorInfo(
            row.Name,
            row.JobTitle,
            row.PictureFileId is { } pic ? AnnouncementAccess.FileUrl(pic) : null
        );
    }

    internal static async Task<Dictionary<Guid, AuthorInfo>> LoadAuthorsAsync(
        AppDbContext db,
        IReadOnlyCollection<Guid> authorIds,
        CancellationToken ct
    )
    {
        var rows = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => authorIds.Contains(e.Id))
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

        return rows.ToDictionary(
            r => r.Id,
            r => new AuthorInfo(
                r.Name,
                r.JobTitle,
                r.PictureFileId is { } pic ? AnnouncementAccess.FileUrl(pic) : null
            )
        );
    }

    private static async Task<IReadOnlyList<MentionedPerson>> LoadMentionsAsync(
        AppDbContext db,
        Guid announcementId,
        CancellationToken ct
    ) =>
        await (
            from m in db.Set<AnnouncementMention>().AsNoTracking()
            join e in db.Set<Employee>().AsNoTracking() on m.EmployeeId equals e.Id
            where m.AnnouncementId == announcementId
            orderby e.Name
            select new MentionedPerson(e.Id, e.Name)
        ).ToListAsync(ct);
}

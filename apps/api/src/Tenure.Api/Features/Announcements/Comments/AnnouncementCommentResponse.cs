using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements.Comments;

public sealed record CommentCapabilities(bool Edit, bool Delete);

public sealed record AnnouncementCommentReply(
    Guid Id,
    Guid ParentCommentId,
    Guid AuthorId,
    string AuthorName,
    string AuthorJobTitle,
    string? AuthorPictureUrl,
    string Body,
    IReadOnlyList<MentionedPerson> Mentions,
    IReadOnlyList<AttachmentResponse> Attachments,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    int LikeCount,
    bool LikedByMe,
    CommentCapabilities Can
);

public sealed record AnnouncementCommentResponse(
    Guid Id,
    Guid? ParentCommentId,
    Guid AuthorId,
    string AuthorName,
    string AuthorJobTitle,
    string? AuthorPictureUrl,
    string Body,
    IReadOnlyList<MentionedPerson> Mentions,
    IReadOnlyList<AttachmentResponse> Attachments,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    int LikeCount,
    bool LikedByMe,
    CommentCapabilities Can,
    IReadOnlyList<AnnouncementCommentReply> Replies
)
{
    internal static async Task<AnnouncementCommentResponse> LoadOneAsync(
        AppDbContext db,
        Access access,
        CurrentUser user,
        AnnouncementComment comment,
        CancellationToken ct
    )
    {
        var list = await LoadBatchAsync(
            db,
            access,
            user,
            [comment],
            includeReplies: comment.ParentCommentId is null,
            ct
        );
        return list[0];
    }

    private sealed record BatchData(
        Dictionary<Guid, AnnouncementResponse.AuthorInfo> Authors,
        Dictionary<Guid, IReadOnlyList<MentionedPerson>> Mentions,
        Dictionary<Guid, IReadOnlyList<AttachmentResponse>> Files,
        Dictionary<Guid, int> LikeCounts,
        HashSet<Guid> LikedByMe,
        Guid Me,
        bool IsAdmin
    );

    internal static async Task<IReadOnlyList<AnnouncementCommentResponse>> LoadBatchAsync(
        AppDbContext db,
        Access access,
        CurrentUser user,
        IReadOnlyList<AnnouncementComment> topLevel,
        bool includeReplies,
        CancellationToken ct
    )
    {
        if (topLevel.Count == 0)
        {
            return [];
        }

        var parentIds = topLevel.Select(c => c.Id).ToList();
        var replies = includeReplies ? await LoadRepliesAsync(db, parentIds, ct) : [];
        var allComments = topLevel.Concat(replies).ToList();
        var data = await LoadBatchDataAsync(db, allComments, user.EmployeeId, access.IsAdmin, ct);

        var repliesByParent = replies
            .GroupBy(r => r.ParentCommentId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<AnnouncementCommentReply>)[.. g.Select(r => ToReply(r, data))]
            );

        return
        [
            .. topLevel.Select(c =>
                ToResponse(c, data, repliesByParent.GetValueOrDefault(c.Id) ?? [])
            ),
        ];
    }

    private static Task<List<AnnouncementComment>> LoadRepliesAsync(
        AppDbContext db,
        List<Guid> parentIds,
        CancellationToken ct
    ) =>
        db.Set<AnnouncementComment>()
            .AsNoTracking()
            .Where(c => c.ParentCommentId != null && parentIds.Contains(c.ParentCommentId.Value))
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .ToListAsync(ct);

    private static async Task<BatchData> LoadBatchDataAsync(
        AppDbContext db,
        IReadOnlyList<AnnouncementComment> allComments,
        Guid me,
        bool isAdmin,
        CancellationToken ct
    )
    {
        var allIds = allComments.Select(c => c.Id).ToList();
        var authorIds = allComments.Select(c => c.AuthorId).Distinct().ToList();
        var authors = await AnnouncementResponse.LoadAuthorsAsync(db, authorIds, ct);
        var mentions = await LoadMentionsAsync(db, allIds, ct);
        var files = await LoadFilesAsync(db, allIds, ct);
        var likeCounts = await db.Set<AnnouncementCommentLike>()
            .AsNoTracking()
            .Where(l => allIds.Contains(l.AnnouncementCommentId))
            .GroupBy(l => l.AnnouncementCommentId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);
        var likedByMe = await db.Set<AnnouncementCommentLike>()
            .AsNoTracking()
            .Where(l => allIds.Contains(l.AnnouncementCommentId) && l.EmployeeId == me)
            .Select(l => l.AnnouncementCommentId)
            .ToHashSetAsync(ct);

        return new BatchData(authors, mentions, files, likeCounts, likedByMe, me, isAdmin);
    }

    private static async Task<Dictionary<Guid, IReadOnlyList<MentionedPerson>>> LoadMentionsAsync(
        AppDbContext db,
        List<Guid> allIds,
        CancellationToken ct
    )
    {
        var rows = await (
            from m in db.Set<AnnouncementCommentMention>().AsNoTracking()
            join e in db.Set<Employee>().AsNoTracking() on m.EmployeeId equals e.Id
            where allIds.Contains(m.AnnouncementCommentId)
            orderby e.Name
            select new
            {
                m.AnnouncementCommentId,
                m.EmployeeId,
                e.Name,
            }
        ).ToListAsync(ct);

        return rows.GroupBy(m => m.AnnouncementCommentId)
            .ToDictionary(
                g => g.Key,
                g =>
                    (IReadOnlyList<MentionedPerson>)
                        [.. g.Select(x => new MentionedPerson(x.EmployeeId, x.Name))]
            );
    }

    private static async Task<Dictionary<Guid, IReadOnlyList<AttachmentResponse>>> LoadFilesAsync(
        AppDbContext db,
        List<Guid> allIds,
        CancellationToken ct
    )
    {
        var rows = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f =>
                f.OwnerKind == FileOwnerKind.AnnouncementCommentAttachment
                && allIds.Contains(f.OwnerId)
            )
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.Id)
            .Select(f => new
            {
                f.OwnerId,
                f.Id,
                f.FileName,
                f.ContentType,
                f.SizeBytes,
            })
            .ToListAsync(ct);

        return rows.GroupBy(f => f.OwnerId)
            .ToDictionary(
                g => g.Key,
                g =>
                    (IReadOnlyList<AttachmentResponse>)
                        [
                            .. g.Select(f => new AttachmentResponse(
                                f.Id,
                                f.FileName,
                                f.ContentType,
                                f.SizeBytes,
                                AnnouncementAccess.FileUrl(f.Id)
                            )),
                        ]
            );
    }

    private static AnnouncementCommentReply ToReply(AnnouncementComment r, BatchData data)
    {
        var author = data.Authors[r.AuthorId];
        return new AnnouncementCommentReply(
            r.Id,
            r.ParentCommentId!.Value,
            r.AuthorId,
            author.Name,
            author.JobTitle,
            author.PictureUrl,
            r.Body,
            data.Mentions.GetValueOrDefault(r.Id) ?? [],
            data.Files.GetValueOrDefault(r.Id) ?? [],
            r.CreatedAt,
            AnnouncementResponse.EditedAtOf(r.CreatedAt, r.UpdatedAt, r.UpdatedBy),
            data.LikeCounts.GetValueOrDefault(r.Id),
            data.LikedByMe.Contains(r.Id),
            new CommentCapabilities(
                AnnouncementsRules.CanEdit(r.AuthorId, data.Me),
                AnnouncementsRules.CanDelete(r.AuthorId, data.Me, data.IsAdmin)
            )
        );
    }

    private static AnnouncementCommentResponse ToResponse(
        AnnouncementComment c,
        BatchData data,
        IReadOnlyList<AnnouncementCommentReply> replies
    )
    {
        var author = data.Authors[c.AuthorId];
        return new AnnouncementCommentResponse(
            c.Id,
            c.ParentCommentId,
            c.AuthorId,
            author.Name,
            author.JobTitle,
            author.PictureUrl,
            c.Body,
            data.Mentions.GetValueOrDefault(c.Id) ?? [],
            data.Files.GetValueOrDefault(c.Id) ?? [],
            c.CreatedAt,
            AnnouncementResponse.EditedAtOf(c.CreatedAt, c.UpdatedAt, c.UpdatedBy),
            data.LikeCounts.GetValueOrDefault(c.Id),
            data.LikedByMe.Contains(c.Id),
            new CommentCapabilities(
                AnnouncementsRules.CanEdit(c.AuthorId, data.Me),
                AnnouncementsRules.CanDelete(c.AuthorId, data.Me, data.IsAdmin)
            ),
            replies
        );
    }
}

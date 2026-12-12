using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// Pure announcement visibility, audience, ownership and reply rules (02-rules/announcements-and-praise.md
/// ANN-02 to ANN-14; 05-architecture.md API-09).
/// </summary>
public static class AnnouncementsRules
{
    public const int MaxAttachments = 5;
    public const int MaxCommentAttachments = 3;
    public const int MaxAudienceIds = 500;
    public const int DefaultFeedPageSize = 10;
    public const int DefaultCommentPageSize = 20;

    /// <summary>
    /// ANN-03: Everyone takes an empty audience list; every other scope requires at least one id.
    /// </summary>
    public static bool IsValidAudience(
        AudienceScope scope,
        IReadOnlyCollection<Guid> audienceIds
    ) => scope == AudienceScope.Everyone ? audienceIds.Count == 0 : audienceIds.Count > 0;

    /// <summary>
    /// ANN-04: who can see an announcement, worked out live from the reader's current company,
    /// department and identity. The author and every Admin always see every announcement.
    /// </summary>
    public static bool CanSee(
        AudienceScope scope,
        IReadOnlyCollection<Guid> audienceIds,
        Guid authorId,
        Guid readerId,
        Guid readerCompanyId,
        Guid? readerDepartmentId,
        bool readerIsAdmin
    )
    {
        if (readerIsAdmin || authorId == readerId)
        {
            return true;
        }

        return scope switch
        {
            AudienceScope.Everyone => true,
            AudienceScope.Company => audienceIds.Contains(readerCompanyId),
            AudienceScope.Department => readerDepartmentId is { } departmentId
                && audienceIds.Contains(departmentId),
            AudienceScope.Employees => audienceIds.Contains(readerId),
            _ => false,
        };
    }

    /// <summary>ANN-07, ANN-12: only the author edits an announcement or comment.</summary>
    public static bool CanEdit(Guid authorId, Guid callerId) => authorId == callerId;

    /// <summary>ANN-08, ANN-12: the author or any Admin deletes an announcement or comment.</summary>
    public static bool CanDelete(Guid authorId, Guid callerId, bool callerIsAdmin) =>
        authorId == callerId || callerIsAdmin;

    /// <summary>ANN-11: a reply targets a top-level comment of the same announcement.</summary>
    public static bool IsValidReplyParent(
        Guid announcementId,
        Guid parentAnnouncementId,
        Guid? parentOfParentId
    ) => parentAnnouncementId == announcementId && parentOfParentId is null;

    /// <summary>
    /// What the audit trail shows and searches for a comment, which has no title of its own
    /// (ACT-07): "Comment on All-hands recap".
    /// </summary>
    public static string CommentActivityLabel(string announcementTitle) =>
        $"Comment on {announcementTitle}";

    /// <summary>The 1-based page that holds the item at a 0-based position in a list.</summary>
    public static int PageOf(int position, int pageSize) => (position / pageSize) + 1;
}

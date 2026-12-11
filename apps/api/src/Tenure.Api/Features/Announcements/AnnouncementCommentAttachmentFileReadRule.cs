using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// File download rule for announcement comment attachments (SEC-52, X-62, API-04): allowed
/// exactly when the caller can see the comment's announcement (ANN-04).
/// </summary>
internal sealed class AnnouncementCommentAttachmentFileReadRule(
    Access access,
    CurrentUser user,
    AppDbContext db
) : IFileReadRule
{
    public FileOwnerKind OwnerKind => FileOwnerKind.AnnouncementCommentAttachment;

    public async Task<bool> CanReadAsync(Guid commentId, CancellationToken ct)
    {
        var announcement = await (
            from comment in db.Set<AnnouncementComment>().AsNoTracking()
            join post in db.Set<Announcement>().AsNoTracking()
                on comment.AnnouncementId equals post.Id
            where comment.Id == commentId
            select post
        ).SingleOrDefaultAsync(ct);
        return announcement is not null
            && await AnnouncementAccess.CanSeeAsync(db, access, user, announcement, ct);
    }
}

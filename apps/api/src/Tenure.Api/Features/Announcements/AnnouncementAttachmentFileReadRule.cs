using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// File download rule for announcement attachments (SEC-52, X-62, API-04): allowed exactly when
/// the caller can see the announcement (ANN-04).
/// </summary>
internal sealed class AnnouncementAttachmentFileReadRule(
    Access access,
    CurrentUser user,
    AppDbContext db
) : IFileReadRule
{
    public FileOwnerKind OwnerKind => FileOwnerKind.AnnouncementAttachment;

    public async Task<bool> CanReadAsync(Guid announcementId, CancellationToken ct)
    {
        var announcement = await db.Set<Announcement>()
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == announcementId, ct);
        return announcement is not null
            && await AnnouncementAccess.CanSeeAsync(db, access, user, announcement, ct);
    }
}

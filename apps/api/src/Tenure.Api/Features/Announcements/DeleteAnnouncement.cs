using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>DELETE /api/v1/announcements/{id}</c>: the author or any Admin deletes an announcement,
/// removing its comments, replies, likes, mentions and stored files (ANN-08, DM-111).
/// </summary>
public static class DeleteAnnouncement
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteAnnouncement))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        if (!access.IsSelf(announcement.AuthorId) && !access.IsAdmin)
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var commentIds = await db.Set<AnnouncementComment>()
            .Where(c => c.AnnouncementId == announcement.Id)
            .Select(c => c.Id)
            .ToListAsync(ct);

        await uploads.DeleteForOwnerAsync(
            FileOwnerKind.AnnouncementAttachment,
            announcement.Id,
            ct
        );
        await uploads.DeleteForOwnersAsync(
            FileOwnerKind.AnnouncementCommentAttachment,
            commentIds,
            ct
        );

        db.Remove(announcement);
        activity.Record(ActivityAction.Deleted, announcement);
        await uploads.SaveAsync(ct);

        return TypedResults.NoContent();
    }
}

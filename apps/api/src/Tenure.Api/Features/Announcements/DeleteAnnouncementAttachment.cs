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
/// <c>DELETE /api/v1/announcements/{id}/attachments/{attachmentId}</c>: the author removes an
/// attachment from their announcement (ANN-07, DM-111).
/// </summary>
public static class DeleteAnnouncementAttachment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/attachments/{attachmentId:guid}", Handle)
            .WithName(nameof(DeleteAnnouncementAttachment))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid attachmentId,
        AppDbContext db,
        Access access,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        if (!access.IsSelf(announcement.AuthorId))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var stored = await db.Set<StoredFile>()
            .SingleOrDefaultAsync(
                f =>
                    f.Id == attachmentId
                    && f.OwnerKind == FileOwnerKind.AnnouncementAttachment
                    && f.OwnerId == announcement.Id,
                ct
            )
            ?? throw new DomainException(CommonErrors.NotFound);

        uploads.Delete(stored);
        activity.Record(
            ActivityAction.Updated,
            announcement,
            new ActivityDetails([new FieldChange("attachmentRemoved", stored.FileName, null)])
        );
        await uploads.SaveAsync(ct);

        return TypedResults.NoContent();
    }
}

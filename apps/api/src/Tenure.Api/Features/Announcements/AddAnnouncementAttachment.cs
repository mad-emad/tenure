using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>POST /api/v1/announcements/{id}/attachments</c>: the author attaches an uploaded file or,
/// in a demo organization, a built-in sample; at most 5 per announcement (ANN-02, ANN-07, X-60,
/// X-61, X-64).
/// </summary>
public static class AddAnnouncementAttachment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/attachments", Handle)
            .WithName(nameof(AddAnnouncementAttachment))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<AttachmentResponse>> Handle(
        Guid id,
        IFormFile? file,
        [FromForm, StringLength(AnnouncementAccess.SampleKeyMaxLength)] string? sampleKey,
        AppDbContext db,
        RowLocks locks,
        Access access,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Announcement>(id, ct);
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        if (!access.IsSelf(announcement.AuthorId))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var count = await db.Set<StoredFile>()
            .CountAsync(
                f => f.OwnerKind == FileOwnerKind.AnnouncementAttachment && f.OwnerId == id,
                ct
            );
        if (count >= AnnouncementsRules.MaxAttachments)
        {
            throw new InvalidRequestException("file", "An announcement has at most 5 files.");
        }

        var stored = await uploads.AttachAsync(
            file,
            TextInput.Clean(sampleKey),
            FileOwnerKind.AnnouncementAttachment,
            announcement.Id,
            FilePurpose.Document,
            "file",
            ct
        );
        activity.Record(
            ActivityAction.Updated,
            announcement,
            new ActivityDetails([new FieldChange("attachmentAdded", null, stored.FileName)])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var url = AnnouncementAccess.FileUrl(stored.Id);
        return TypedResults.Created(
            url,
            new AttachmentResponse(
                stored.Id,
                stored.FileName,
                stored.ContentType,
                stored.SizeBytes,
                url
            )
        );
    }
}

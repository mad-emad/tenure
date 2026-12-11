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
using Tenure.Api.Features.Exits.Domain;

namespace Tenure.Api.Features.Exits.Requests;

/// <summary>
/// <c>POST /api/v1/exits/{id}/attachments</c>: the filer attaches a file (or built-in sample in a
/// demo organization) while the exit request is Waiting; at most five files (EXIT-03, EXIT-05,
/// X-60, X-61, X-64).
/// </summary>
public static class AddExitAttachment
{
    public const int SampleKeyMaxLength = 100;

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/attachments", Handle)
            .WithName(nameof(AddExitAttachment))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<ExitAttachmentResponse>> Handle(
        Guid id,
        IFormFile? file,
        [FromForm, StringLength(SampleKeyMaxLength)] string? sampleKey,
        AppDbContext db,
        RowLocks locks,
        Access access,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<ExitRequest>(id, ct);
        var exit = await db.RequireAsync<ExitRequest>(id, ct);

        if (!access.IsSelf(exit.FiledById))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        exit.EnsureWaiting();
        var count = await db.Set<StoredFile>()
            .CountAsync(
                f => f.OwnerKind == FileOwnerKind.ExitRequestAttachment && f.OwnerId == exit.Id,
                ct
            );
        if (count >= ExitsRules.MaxAttachments)
        {
            throw new InvalidRequestException(
                "file",
                $"An exit request has at most {ExitsRules.MaxAttachments} files."
            );
        }

        var stored = await uploads.AttachAsync(
            file,
            TextInput.Clean(sampleKey),
            FileOwnerKind.ExitRequestAttachment,
            exit.Id,
            FilePurpose.Document,
            "file",
            ct
        );
        // The request row is written, so a concurrent decision fails this save (X-43).
        db.Entry(exit).Property(e => e.Reason).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            exit,
            new ActivityDetails([new FieldChange("attachmentAdded", null, stored.FileName)])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var url = ExitDetailResponse.FileUrl(stored.Id);
        return TypedResults.Created(
            url,
            new ExitAttachmentResponse(
                stored.Id,
                stored.FileName,
                stored.ContentType,
                stored.SizeBytes,
                url
            )
        );
    }
}

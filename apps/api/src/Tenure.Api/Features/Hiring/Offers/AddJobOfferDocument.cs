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
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Offers;

/// <summary>
/// <c>POST /api/v1/job-offers/{id}/documents</c>: an Admin attaches a contract file (or sample
/// key in a demo organization) to a Draft offer; an offer holds at most five (HIRE-20, HIRE-22,
/// HIRE-27, X-60, X-61, X-64).
/// </summary>
public static class AddJobOfferDocument
{
    public const int SampleKeyMaxLength = 100;

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/documents", Handle)
            .WithName(nameof(AddJobOfferDocument))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<JobOfferDocumentResponse>> Handle(
        Guid id,
        IFormFile? file,
        [FromForm, StringLength(SampleKeyMaxLength)] string? sampleKey,
        AppDbContext db,
        RowLocks locks,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var candidateId = await db.Set<JobOffer>()
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => (Guid?)o.CandidateId)
            .SingleOrDefaultAsync(ct)
            ?? throw new DomainException(CommonErrors.NotFound);

        await locks.LockAsync<Candidate>(candidateId, ct);
        var candidate = await db.RequireAsync<Candidate>(candidateId, ct);
        candidate.EnsureNotHired();
        var offer = await db.RequireAsync<JobOffer>(id, ct);
        offer.EnsureDraft();

        var count = await db.Set<StoredFile>()
            .CountAsync(
                f => f.OwnerKind == FileOwnerKind.JobOfferDocument && f.OwnerId == offer.Id,
                ct
            );
        if (count >= HiringRules.MaxOfferDocuments)
        {
            throw new InvalidRequestException(
                "file",
                $"An offer has at most {HiringRules.MaxOfferDocuments} documents."
            );
        }

        var stored = await uploads.AttachAsync(
            file,
            TextInput.Clean(sampleKey),
            FileOwnerKind.JobOfferDocument,
            offer.Id,
            FilePurpose.Document,
            "file",
            ct
        );
        // The offer row is written, so a concurrent release fails this save (X-43).
        db.Entry(offer).Property(o => o.JobTitle).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            offer,
            new ActivityDetails([new FieldChange("documentAdded", null, stored.FileName)])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var url = CandidateDetailResponse.FileUrl(stored.Id);
        return TypedResults.Created(
            url,
            new JobOfferDocumentResponse(
                stored.Id,
                stored.FileName,
                stored.ContentType,
                stored.SizeBytes,
                url
            )
        );
    }
}

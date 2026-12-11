using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Offers;

/// <summary>
/// <c>DELETE /api/v1/job-offers/{id}/documents/{documentId}</c>: an Admin removes a document
/// from a Draft offer; sample bytes stay untouched (HIRE-22, HIRE-27, X-64).
/// </summary>
public static class DeleteJobOfferDocument
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/documents/{documentId:guid}", Handle)
            .WithName(nameof(DeleteJobOfferDocument))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid documentId,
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

        var stored = await db.Set<StoredFile>()
            .SingleOrDefaultAsync(
                f =>
                    f.Id == documentId
                    && f.OwnerKind == FileOwnerKind.JobOfferDocument
                    && f.OwnerId == offer.Id,
                ct
            )
            ?? throw new DomainException(CommonErrors.NotFound);

        uploads.Delete(stored);
        // The offer row is written, so a concurrent release fails this save (X-43).
        db.Entry(offer).Property(o => o.JobTitle).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            offer,
            new ActivityDetails([new FieldChange("documentRemoved", stored.FileName, null)])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);

        return TypedResults.NoContent();
    }
}

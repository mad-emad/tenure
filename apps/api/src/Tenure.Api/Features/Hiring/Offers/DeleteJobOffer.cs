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
/// <c>DELETE /api/v1/job-offers/{id}</c>: an Admin deletes an offer in any status while the
/// candidate is not hired, removing its documents too (HIRE-05, HIRE-26, X-63).
/// </summary>
public static class DeleteJobOffer
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteJobOffer))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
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

        var documents = await db.Set<StoredFile>()
            .Where(f => f.OwnerKind == FileOwnerKind.JobOfferDocument && f.OwnerId == offer.Id)
            .ToListAsync(ct);
        foreach (var document in documents)
        {
            uploads.Delete(document);
        }

        db.Remove(offer);
        activity.Record(
            ActivityAction.Deleted,
            offer,
            new ActivityDetails([new FieldChange("candidate", candidate.Name, null)])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);

        return TypedResults.NoContent();
    }
}

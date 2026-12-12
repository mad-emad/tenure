using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Candidates;

/// <summary>
/// <c>DELETE /api/v1/candidates/{id}</c>: an Admin deletes a candidate who has not been hired,
/// removing their tasks, offer and offer files (HIRE-05, X-63, DM-111).
/// </summary>
public static class DeleteCandidate
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteCandidate))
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
        // HIRE-05, HIRE-44: lock the candidate row and re-read it, so this waits for a concurrent
        // "Hire" and then refuses a now-hired candidate instead of changing it.
        await locks.LockAsync<Candidate>(id, ct);
        var candidate = await db.RequireAsync<Candidate>(id, ct);
        candidate.EnsureNotHired();

        var offerId = await db.Set<JobOffer>()
            .Where(o => o.CandidateId == id)
            .Select(o => (Guid?)o.Id)
            .SingleOrDefaultAsync(ct);
        if (offerId is { } ownedOffer)
        {
            await uploads.DeleteForOwnerAsync(FileOwnerKind.JobOfferDocument, ownedOffer, ct);
        }

        db.Remove(candidate);
        activity.Record(ActivityAction.Deleted, candidate);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);
        return TypedResults.NoContent();
    }
}

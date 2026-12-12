using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Tasks;

/// <summary><c>DELETE /api/v1/candidates/{id}/tasks/{taskId}</c>: an Admin removes a task while the candidate is not hired (HIRE-05, HIRE-11).</summary>
public static class DeleteCandidateTask
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/tasks/{taskId:guid}", Handle)
            .WithName(nameof(DeleteCandidateTask))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid taskId,
        AppDbContext db,
        RowLocks locks,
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

        var task = await db.Set<CandidateTask>()
            .SingleOrDefaultAsync(t => t.Id == taskId && t.CandidateId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);

        db.Remove(task);
        activity.Record(ActivityAction.Deleted, task);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}

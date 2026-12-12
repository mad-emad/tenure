using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Documents;

/// <summary>
/// Daily run of X-47 for employee documents: verifies any Waiting document left without an
/// eligible Admin decider (for example after the last other Admin's end date passed). Idempotent
/// (API-40).
/// </summary>
internal sealed class DocumentsDailyTask(AppDbContext db, WaitingSteps steps) : IDailyTask
{
    public async Task RunAsync(
        Guid organizationId,
        DateOnly organizationToday,
        CancellationToken ct
    )
    {
        await steps.TakeOrphanedStepsAsync(ct);
        await db.SaveChangesAsync(ct);
    }
}

using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Compensation;

/// <summary>
/// The daily run of X-47 for loans: approves every Waiting loan left without an eligible Admin,
/// for example after the last other Admin's end date passed. Running it twice changes nothing
/// more, because an approved loan is no longer Waiting (API-40).
/// </summary>
public sealed class CompensationDailyTask(AppDbContext db, WaitingSteps steps) : IDailyTask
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

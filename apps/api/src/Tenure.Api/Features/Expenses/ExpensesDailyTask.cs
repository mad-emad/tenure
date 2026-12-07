using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Expenses;

/// <summary>
/// The daily run of X-47 for expense requests: takes every step left without an eligible decider,
/// for example after the manager's end date passed. Running it twice changes nothing more,
/// because a step taken leaves the state it waited in (API-40).
/// </summary>
public sealed class ExpensesDailyTask(AppDbContext db, WaitingSteps steps) : IDailyTask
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

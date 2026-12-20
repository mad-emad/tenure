using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Leave;

/// <summary>
/// The daily run of X-47 for leave requests: takes every Waiting request left without an eligible
/// decider. Runs inside a transaction, because each approval locks the person's row (DM-157).
/// </summary>
public sealed class LeaveDailyTask(AppDbContext db, LeaveWaitingSteps steps) : IDailyTask
{
    public async Task RunAsync(
        Guid organizationId,
        DateOnly organizationToday,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await steps.TakeOrphanedStepsAsync(ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}

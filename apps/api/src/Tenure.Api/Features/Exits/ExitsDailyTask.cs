using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Exits;

/// <summary>
/// The daily run of X-47 for exit requests: approves any Waiting exit left without an eligible
/// Admin decider (for example after another Admin's end date passed). Runs inside a transaction
/// because <see cref="IEmployeeDirectory.EnsureMayLeaveAsync"/> locks the organization row.
/// </summary>
public sealed class ExitsDailyTask(AppDbContext db, WaitingSteps steps) : IDailyTask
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

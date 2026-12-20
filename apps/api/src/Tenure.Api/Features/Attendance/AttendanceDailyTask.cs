using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// The daily run of X-47 for attendance corrections: takes every Waiting correction left without
/// an eligible decider, for example after the manager's end date passed. Running it twice
/// changes nothing more, because an approved correction is no longer Waiting (API-40). Runs
/// inside a transaction, because each approval locks the person's row (DM-157).
/// </summary>
public sealed class AttendanceDailyTask(AppDbContext db, WaitingSteps steps) : IDailyTask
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

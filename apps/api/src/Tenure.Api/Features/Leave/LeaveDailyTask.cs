using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Leave;

public sealed class LeaveDailyTask(AppDbContext db, LeaveWaitingSteps steps) : IDailyTask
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

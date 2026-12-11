using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits.Domain;

namespace Tenure.Api.Features.Exits;

/// <summary>
/// <see cref="IWaitingSteps"/> for exit requests (02-rules/cross-cutting.md X-47, EXIT-10): every
/// Waiting exit request left without an eligible Admin decider is approved automatically and ends
/// the employee's employment. The caller saves.
/// </summary>
public sealed class WaitingSteps(
    AppDbContext db,
    Access access,
    IEmployeeDirectory directory,
    OrgClock clock,
    IActivityLog activity
) : IWaitingSteps
{
    public async Task TakeOrphanedStepsAsync(CancellationToken ct)
    {
        var waiting = await db.Set<ExitRequest>()
            .Where(r => r.Status == ExitRequestStatus.Waiting)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .ToListAsync(ct);
        foreach (var request in waiting)
        {
            await ExitApproval.TryAutoApproveAsync(
                db,
                access,
                directory,
                clock,
                activity,
                request,
                skipIfBlocked: true,
                ct
            );
        }
    }
}

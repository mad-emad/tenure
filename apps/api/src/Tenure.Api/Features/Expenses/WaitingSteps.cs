using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Expenses.ExpenseRequests;

namespace Tenure.Api.Features.Expenses;

/// <summary>
/// <see cref="IWaitingSteps"/> for expense requests (02-rules/cross-cutting.md X-47, EXP-24):
/// every Waiting request nobody but its owner could decide is approved, and every Approved request
/// no Admin but its owner could mark paid is marked paid, by the system. The caller saves.
/// </summary>
public sealed class WaitingSteps(
    AppDbContext db,
    Access access,
    OrgClock clock,
    IActivityLog activity
) : IWaitingSteps
{
    public async Task TakeOrphanedStepsAsync(CancellationToken ct)
    {
        var open = await db.Set<ExpenseRequest>()
            .Where(r =>
                r.Status == ExpenseRequestStatus.Waiting
                || r.Status == ExpenseRequestStatus.Approved
            )
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .ToListAsync(ct);
        foreach (var request in open)
        {
            await ExpenseApproval.TakeAutomaticStepsAsync(access, clock, activity, request, ct);
        }
    }
}

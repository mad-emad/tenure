using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Compensation.Loans;

namespace Tenure.Api.Features.Compensation;

/// <summary>
/// <see cref="IWaitingSteps"/> for loans (02-rules/cross-cutting.md X-47, LOAN-13): every Waiting
/// loan that no Admin but its owner could decide is approved by the system. A loan's Paid out and
/// Completed steps are never taken automatically (X-47). The caller saves.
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
        var waiting = await db.Set<Loan>()
            .Where(l => l.Status == LoanStatus.Waiting)
            .OrderBy(l => l.CreatedAt)
            .ThenBy(l => l.Id)
            .ToListAsync(ct);
        foreach (var loan in waiting)
        {
            var deciders = await access.EligibleDecidersAsync(
                LoanApproval.Decision,
                loan.EmployeeId,
                ct
            );
            if (deciders.Count == 0)
            {
                LoanApproval.ApproveAutomatically(clock, activity, loan);
            }
        }
    }
}

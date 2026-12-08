using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Leave.Requests;

namespace Tenure.Api.Features.Leave;

public sealed class LeaveWaitingSteps(
    AppDbContext db,
    Access access,
    LeaveRequestChecks checks,
    OrgClock clock,
    IActivityLog activity
) : IWaitingSteps
{
    public async Task TakeOrphanedStepsAsync(CancellationToken ct)
    {
        var requests = await db.Set<LeaveRequest>()
            .Where(request => request.Status == LeaveRequestStatus.Waiting)
            .OrderBy(request => request.CreatedAt)
            .ThenBy(request => request.Id)
            .ToListAsync(ct);
        foreach (var request in requests)
        {
            var deciders = await access.EligibleDecidersAsync(
                DecisionKind.Leave,
                request.EmployeeId,
                ct
            );
            if (deciders.Count == 0 && await CanApproveAsync(request, ct))
            {
                LeaveWorkflow.ApproveAutomatically(request, clock, activity);
            }
        }
    }

    private async Task<bool> CanApproveAsync(LeaveRequest request, CancellationToken ct)
    {
        try
        {
            await checks.CheckApprovalAsync(request, clock.Today, ct);
            return true;
        }
        catch (DomainException error)
            when (error.Error == LeaveErrors.OutsideEmploymentAtApproval
                || error.Error == LeaveErrors.DaysHaveAttendanceAtApproval
                || error.Error == LeaveErrors.InsufficientBalanceAtApproval
            )
        {
            // X-47 keeps a request Waiting when its approval rules fail.
            return false;
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.AttendanceCorrections;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// <see cref="IWaitingSteps"/> for attendance corrections (02-rules/cross-cutting.md X-47): every
/// Waiting correction that no one but its requester could decide is approved by the system. One
/// whose approval check fails stays Waiting for the next run. As a manual approval, it first
/// locks the person's row (DM-157), so it runs inside the caller's transaction; the caller saves.
/// </summary>
public sealed class WaitingSteps(
    AppDbContext db,
    Access access,
    RowLocks locks,
    OrgClock clock,
    IActivityLog activity
) : IWaitingSteps
{
    public async Task TakeOrphanedStepsAsync(CancellationToken ct)
    {
        var waiting = await db.Set<AttendanceCorrection>()
            .Where(c => c.Status == AttendanceCorrectionStatus.Waiting)
            .OrderBy(c => c.Date)
            .ThenBy(c => c.Id)
            .ToListAsync(ct);
        foreach (var correction in waiting)
        {
            var deciders = await access.EligibleDecidersAsync(
                CorrectionApproval.Kind,
                correction.EmployeeId,
                ct
            );
            if (deciders.Count == 0)
            {
                await locks.LockAsync<Employee>(correction.EmployeeId, ct);
                await CorrectionApproval.TryApproveAutomaticallyAsync(
                    db,
                    clock,
                    activity,
                    correction,
                    ct
                );
            }
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary>The checks before approving or rejecting a correction (ATT-54, AUTHZ-10, X-43).</summary>
internal static class CorrectionDecision
{
    /// <summary>
    /// Loads a Waiting correction the caller may decide. A caller who can decide nothing (neither
    /// an Admin nor anyone's manager) is refused with 403 whatever the id, except on their own
    /// correction, which answers the own-request code (AUTHZ-05, AUTHZ-10).
    /// </summary>
    public static async Task<AttendanceCorrection> RequireDecidableAsync(
        AppDbContext db,
        Access access,
        Guid id,
        CancellationToken ct
    )
    {
        var correction = await db.Set<AttendanceCorrection>()
            .SingleOrDefaultAsync(c => c.Id == id, ct);
        if (correction is null)
        {
            throw new DomainException(
                access.IsAdmin || await access.HasDirectReportsAsync(ct)
                    ? CommonErrors.NotFound
                    : CommonErrors.Forbidden
            );
        }

        await access.EnsureMayDecideAsync(CorrectionApproval.Kind, correction.EmployeeId, ct);
        if (correction.Status != AttendanceCorrectionStatus.Waiting)
        {
            throw DomainException.StateChanged(correction.Status);
        }

        return correction;
    }
}

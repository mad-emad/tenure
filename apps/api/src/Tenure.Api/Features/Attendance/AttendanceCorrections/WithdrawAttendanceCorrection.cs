using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary>
/// <c>POST /api/v1/attendance-corrections/{id}/withdraw</c>: the requester removes their Waiting
/// correction; it is deleted and the audit event records it (02-rules/attendance.md ATT-54,
/// X-41).
/// </summary>
public static class WithdrawAttendanceCorrection
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/withdraw", Handle)
            .WithName(nameof(WithdrawAttendanceCorrection))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var correction = await db.RequireAsync<AttendanceCorrection>(id, ct);
        if (!access.IsSelf(correction.EmployeeId))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        if (correction.Status != AttendanceCorrectionStatus.Waiting)
        {
            throw DomainException.StateChanged(correction.Status);
        }

        db.Remove(correction);
        activity.Record(ActivityAction.Withdrawn, correction);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

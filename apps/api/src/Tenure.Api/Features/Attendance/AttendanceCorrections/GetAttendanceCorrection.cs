using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary>
/// <c>GET /api/v1/attendance-corrections/{id}</c>: one correction, for the person, their manager
/// or an Admin, with the day's current punches beside the proposed ones (ATT-53, ATT-57,
/// 04-security.md AUTHZ-29).
/// </summary>
public static class GetAttendanceCorrection
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetAttendanceCorrection))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<CorrectionResponse>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var correction = await db.RequireAsync<AttendanceCorrection>(id, ct);
        if (
            !access.IsSelf(correction.EmployeeId)
            && !access.IsAdmin
            && !await access.IsManagerOfAsync(correction.EmployeeId, ct)
        )
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        return TypedResults.Ok(
            await CorrectionResponse.LoadAsync(db, access, clock, correction, ct)
        );
    }
}

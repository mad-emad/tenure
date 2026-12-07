using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary><c>GET /api/v1/me/attendance-corrections</c>: the caller's own corrections (ATT-57), filterable by status.</summary>
public static class ListMyAttendanceCorrections
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListMyAttendanceCorrections))
            .WithDescription(CorrectionList.Description)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<CorrectionList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AttendanceCorrectionStatus? status,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<AttendanceCorrection>(), ListScope.Me, c => c.EmployeeId);
        return TypedResults.Ok(
            await CorrectionList.PageAsync(db, access, scoped, status, paging, clock, ct)
        );
    }
}

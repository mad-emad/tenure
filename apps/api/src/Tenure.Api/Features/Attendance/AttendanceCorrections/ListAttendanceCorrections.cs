using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary><c>GET /api/v1/attendance-corrections</c>: every correction of the organization, for Admins (ATT-57), filterable by status.</summary>
public static class ListAttendanceCorrections
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListAttendanceCorrections))
            .WithDescription(CorrectionList.Description)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<CorrectionList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AttendanceCorrectionStatus? status,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<AttendanceCorrection>(), ListScope.Everyone, c =>
            c.EmployeeId
        );
        return TypedResults.Ok(
            await CorrectionList.PageAsync(db, access, scoped, status, paging, clock, ct)
        );
    }
}

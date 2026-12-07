using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary><c>GET /api/v1/team/attendance-corrections</c>: the corrections of the caller's direct reports, to decide in My team (ATT-57, ATT-62), filterable by status.</summary>
public static class ListTeamAttendanceCorrections
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListTeamAttendanceCorrections))
            .WithDescription(CorrectionList.Description)
            .RequireAuthorization(Policies.HasDirectReports);

    internal static async Task<Ok<PagedResponse<CorrectionList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AttendanceCorrectionStatus? status,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<AttendanceCorrection>(), ListScope.Team, c =>
            c.EmployeeId
        );
        return TypedResults.Ok(
            await CorrectionList.PageAsync(db, access, scoped, status, paging, clock, ct)
        );
    }
}

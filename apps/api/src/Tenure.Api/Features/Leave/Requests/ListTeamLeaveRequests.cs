using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.Requests;

/// <summary><c>GET /api/v1/team/leave-requests</c>: the requests of the caller's direct reports, to decide in My team (LEAVE-81), filterable by status.</summary>
public static class ListTeamLeaveRequests
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListTeamLeaveRequests))
            .WithDescription(RequestList.Description)
            .RequireAuthorization(Policies.HasDirectReports);

    internal static async Task<Ok<PagedResponse<RequestList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        LeaveRequestStatus? status,
        AppDbContext db,
        Access access,
        IWorkCalendar calendar,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<LeaveRequest>(), ListScope.Team, r => r.EmployeeId);
        return TypedResults.Ok(
            await RequestList.PageAsync(
                db,
                access,
                calendar,
                scoped,
                new RequestFilters { Status = status },
                paging,
                ct
            )
        );
    }
}

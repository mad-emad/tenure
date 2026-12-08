using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.Requests;

/// <summary>
/// <c>GET /api/v1/leave-requests</c>: every request of the organization, for Admins, filterable by
/// status, policy, company, department, person and date range (LEAVE-82).
/// </summary>
public static class ListLeaveRequests
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListLeaveRequests))
            .WithDescription(RequestList.Description)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<RequestList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        [AsParameters] RequestFilters filters,
        AppDbContext db,
        Access access,
        IWorkCalendar calendar,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<LeaveRequest>(), ListScope.Everyone, r => r.EmployeeId);
        return TypedResults.Ok(
            await RequestList.PageAsync(db, access, calendar, scoped, filters, paging, ct)
        );
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.Requests;

/// <summary><c>GET /api/v1/me/leave-requests</c>: the caller's own requests, newest first, filterable by status (LEAVE-80).</summary>
public static class ListMyLeaveRequests
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListMyLeaveRequests))
            .WithDescription(RequestList.Description)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<RequestList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        LeaveRequestStatus? status,
        AppDbContext db,
        Access access,
        IWorkCalendar calendar,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<LeaveRequest>(), ListScope.Me, r => r.EmployeeId);
        return TypedResults.Ok(
            await RequestList.PageAsync(
                db,
                access,
                calendar,
                scoped,
                new RequestFilters { Status = status },
                paging with
                {
                    Sort = paging.Sort ?? "-createdAt",
                },
                ct
            )
        );
    }
}

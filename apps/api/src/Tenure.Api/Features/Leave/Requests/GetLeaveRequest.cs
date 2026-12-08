using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.Requests;

public static class GetLeaveRequest
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetLeaveRequest))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<LeaveRequestResponse>> Handle(
        Guid id,
        AppDbContext db,
        IWorkCalendar calendar,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var request = await db.RequireAsync<LeaveRequest>(id, ct);
        await LeaveRequestAccess.EnsureReadAsync(access, request.EmployeeId, ct);
        return TypedResults.Ok(
            await LeaveRequestResponse.ReadAsync(request, db, calendar, access, clock.Today, ct)
        );
    }
}

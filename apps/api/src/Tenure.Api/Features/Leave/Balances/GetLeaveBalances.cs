using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Leave.Requests;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Balances;

public static class GetLeaveBalances
{
    public sealed record Response(
        DateOnly Today,
        IReadOnlyList<LeavePolicyBalance> Policies,
        bool CanAdjust
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetLeaveBalances))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        Guid id,
        AppDbContext db,
        IWorkCalendar calendar,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        await db.RequireAsync<Employee>(id, ct);
        await LeaveRequestAccess.EnsureReadAsync(access, id, ct);
        var leave = await PersonLeave.LoadAsync(db, calendar, id, ct);
        var policies = LeaveBalances.InScope(
            await LeaveBalances.PoliciesAsync(db, ct),
            leave.Person
        );
        return TypedResults.Ok(
            new Response(
                clock.Today,
                LeaveBalances.For(leave, policies, clock.Today),
                access.IsAdmin && !access.IsSelf(id)
            )
        );
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Leave.Balances;

/// <summary>
/// <c>GET /api/v1/me/leave-balances</c>: the policies the caller is in scope of, with the balance
/// and history of each paid one (02-rules/leave.md LEAVE-04, LEAVE-34, LEAVE-35, LEAVE-80). The
/// request form offers these policies.
/// </summary>
public static class GetMyLeaveBalances
{
    public sealed record Response(DateOnly Today, IReadOnlyList<LeavePolicyBalance> Policies);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetMyLeaveBalances))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        AppDbContext db,
        CurrentUser user,
        IWorkCalendar calendar,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var leave = await PersonLeave.LoadAsync(db, calendar, user.EmployeeId, ct);
        var policies = LeaveBalances.InScope(
            await LeaveBalances.PoliciesAsync(db, ct),
            leave.Person
        );
        return TypedResults.Ok(
            new Response(clock.Today, LeaveBalances.For(leave, policies, clock.Today))
        );
    }
}

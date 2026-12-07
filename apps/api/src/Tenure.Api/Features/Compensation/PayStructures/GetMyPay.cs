using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// <c>GET /api/v1/me/pay</c>: the caller's own pay structure, read-only (COMP-20); a holder never
/// changes their own (X-48), so <c>can.edit</c> is always false here.
/// </summary>
public static class GetMyPay
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle).WithName(nameof(GetMyPay)).RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PayStructureResponse>> Handle(
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        CancellationToken ct
    ) =>
        TypedResults.Ok(
            await PayStructureResponse.LoadAsync(db, access, clock, user.EmployeeId, ct)
        );
}

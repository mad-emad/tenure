using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// <c>GET /api/v1/pay-structures/{employeeId}</c>: a person's pay structure, for holders of the
/// compensation permission only (COMP-21, 04-security.md AUTHZ-30). The person reads their own
/// through <c>GET /api/v1/me/pay</c>.
/// </summary>
public static class GetPayStructure
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{employeeId:guid}", Handle)
            .WithName(nameof(GetPayStructure))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Ok<PayStructureResponse>> Handle(
        Guid employeeId,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    ) => TypedResults.Ok(await PayStructureResponse.LoadAsync(db, access, clock, employeeId, ct));
}

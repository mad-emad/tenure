using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.LeavePolicies;

/// <summary><c>GET /api/v1/leave-policies/{id}</c>: one policy with its audience, for its edit page (LEAVE-04).</summary>
public static class GetLeavePolicy
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetLeavePolicy))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PolicyResponse>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    ) =>
        TypedResults.Ok(
            await PolicyResponse.LoadAsync(db, await db.RequireAsync<LeavePolicy>(id, ct), ct)
        );
}

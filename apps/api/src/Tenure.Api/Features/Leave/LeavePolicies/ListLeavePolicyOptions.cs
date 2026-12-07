using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.LeavePolicies;

/// <summary>
/// <c>GET /api/v1/leave-policies/options</c>: every policy as <c>{ id, name }</c> for the
/// Organization filters and the adjustment form, unpaged and sorted by name (API-59). Admins only,
/// because a person sees only the policies they are in scope of (LEAVE-04).
/// </summary>
public static class ListLeavePolicyOptions
{
    public sealed record Item(Guid Id, string Name, LeavePolicyType Type);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListLeavePolicyOptions))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<List<Item>>> Handle(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(
            await db.Set<LeavePolicy>()
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
                .Select(p => new Item(p.Id, p.Name, p.Type))
                .ToListAsync(ct)
        );
}

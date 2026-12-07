using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Leave.LeavePolicies;

/// <summary>
/// <c>GET /api/v1/leave-policies</c>: every policy for policy management (LEAVE-04, LEAVE-82),
/// searched on the name, with its terms and the size of its audience.
/// </summary>
public static class ListLeavePolicies
{
    public sealed record Item(
        Guid Id,
        string Name,
        TagColor Color,
        LeavePolicyType Type,
        decimal? EntitlementDays,
        AccrualFrequency? AccrualFrequency,
        GrantTiming? GrantTiming,
        ResetFrequency? ResetFrequency,
        decimal? CarryForwardDays,
        DateOnly ValidFrom,
        DateOnly? ValidUntil,
        AudienceScope AudienceScope,
        int AudienceCount
    );

    private static readonly SortKeys<LeavePolicy> Sorts = new("name")
    {
        ["name"] = p => p.Name,
        ["validFrom"] = p => p.ValidFrom,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListLeavePolicies))
            .WithDescription("`q` searches the policy name.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        LeavePolicyType? type,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var query = db.Set<LeavePolicy>().AsNoTracking();
        if (type is { } wanted)
        {
            query = query.Where(p => p.Type == wanted);
        }

        var page = await query
            .WhereSearch(paging.Q, p => p.Name)
            .SortBy(paging.Sort, Sorts)
            .Select(p => new Item(
                p.Id,
                p.Name,
                p.Color,
                p.Type,
                p.EntitlementDays,
                p.AccrualFrequency,
                p.GrantTiming,
                p.ResetFrequency,
                p.CarryForwardDays,
                p.ValidFrom,
                p.ValidUntil,
                p.AudienceScope,
                p.AudienceIds.Length
            ))
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(page);
    }
}

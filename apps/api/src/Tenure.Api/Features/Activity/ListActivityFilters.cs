using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Activity;

/// <summary>
/// <c>GET /api/v1/activity/filters</c>: distinct entity types and action names currently present in
/// the organization's audit trail, respecting SEC-84 compensation visibility.
/// </summary>
public static class ListActivityFilters
{
    public sealed record Response(IReadOnlyList<string> EntityTypes, IReadOnlyList<string> Actions);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/filters", Handle)
            .WithName(nameof(ListActivityFilters))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        AppDbContext db,
        Access access,
        CancellationToken ct
    )
    {
        var canSeeCompensation = access.CanViewPayOf(Guid.Empty);
        var events = db.Set<AuditEvent>().AsNoTracking();
        if (!canSeeCompensation)
        {
            events = events.Where(e =>
                !ActivityRules.CompensationActions.Contains(e.Action)
                && !ActivityRules.CompensationEntityTypes.Contains(e.EntityType)
            );
        }

        var entityTypes = await events
            .Select(e => e.EntityType)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(ct);
        var actions = await events.Select(e => e.Action).Distinct().OrderBy(x => x).ToListAsync(ct);

        return TypedResults.Ok(new Response(entityTypes, actions));
    }
}

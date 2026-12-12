using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>GET /api/v1/assets/summary</c>: server-computed asset summary (02-rules/assets.md AST-42).
/// </summary>
public static class GetAssetSummary
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/summary", Handle)
            .WithName(nameof(GetAssetSummary))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<AssetsRules.Summary>> Handle(
        AppDbContext db,
        CancellationToken ct
    )
    {
        // At most one row per status and condition, however large the register (AST-42).
        var groups = await db.Set<Asset>()
            .GroupBy(a => new { a.Status, a.Condition })
            .Select(g => new
            {
                g.Key.Status,
                g.Key.Condition,
                Count = g.Count(),
            })
            .ToListAsync(ct);

        return TypedResults.Ok(
            AssetsRules.Summarize(groups.Select(g => (g.Status, g.Condition, g.Count)))
        );
    }
}

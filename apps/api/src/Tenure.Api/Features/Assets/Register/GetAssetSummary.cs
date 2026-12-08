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
        var rows = await db.Set<Asset>()
            .AsNoTracking()
            .Select(a => new { a.Status, a.Condition })
            .ToListAsync(ct);

        return TypedResults.Ok(AssetsRules.Summarize(rows.Select(r => (r.Status, r.Condition))));
    }
}

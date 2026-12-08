using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Assets.Register;

public static class GetAsset
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetAsset))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Results<Ok<AssetResponse>, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var response = await AssetResponse.LoadAsync(db, clock, id, ct);
        return response is null ? TypedResults.NotFound() : TypedResults.Ok(response);
    }
}

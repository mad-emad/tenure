using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Praise;

/// <summary><c>GET /api/v1/praise/{id}</c>: one praise record, visible to anyone signed in (PRS-03).</summary>
public static class GetPraise
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetPraise))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PraiseItem>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        CurrentUser user,
        CancellationToken ct
    )
    {
        var praise = await db.RequireAsync<Domain.Praise>(id, ct);
        return TypedResults.Ok(await PraiseItem.LoadOneAsync(db, access, user, praise, ct));
    }
}

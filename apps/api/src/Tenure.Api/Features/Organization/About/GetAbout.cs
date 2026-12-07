using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization.About;

/// <summary><c>GET /api/v1/about</c>: the About page, for anyone signed in (ORG-40).</summary>
public static class GetAbout
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle).WithName(nameof(GetAbout)).RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<AboutResponse>> Handle(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(await AboutResponse.ReadAsync(db, ct));
}

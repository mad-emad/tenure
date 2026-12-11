using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Hiring.Candidates;

/// <summary><c>GET /api/v1/candidates/{id}</c>: full candidate detail with tasks and offer (HIRE-02).</summary>
public static class GetCandidate
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetCandidate))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Results<Ok<CandidateDetailResponse>, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var detail = await CandidateDetailResponse.LoadAsync(db, access, id, clock.Today, ct);
        return detail is null ? TypedResults.NotFound() : TypedResults.Ok(detail);
    }
}

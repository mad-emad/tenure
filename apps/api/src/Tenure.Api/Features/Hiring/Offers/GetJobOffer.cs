using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Hiring.Candidates;

namespace Tenure.Api.Features.Hiring.Offers;

/// <summary>
/// <c>GET /api/v1/job-offers/{id}</c>: an Admin reads a job offer without its pay fields
/// (HIRE-21, AUTHZ-34).
/// </summary>
public static class GetJobOffer
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetJobOffer))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<JobOfferResponse>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var response = await CandidateDetailResponse.LoadOfferByIdAsync(
            db,
            access,
            id,
            clock.Today,
            ct
        ) ?? throw new DomainException(CommonErrors.NotFound);
        return TypedResults.Ok(response);
    }
}

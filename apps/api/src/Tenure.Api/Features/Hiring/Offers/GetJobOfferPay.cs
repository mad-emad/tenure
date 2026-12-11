using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Offers;

/// <summary>
/// A job offer's pay terms, exposed only through <c>/api/v1/job-offers/{id}/pay</c> to holders
/// of the compensation permission (HIRE-21, AUTHZ-34).
/// </summary>
public sealed record JobOfferPayResponse(
    Guid OfferId,
    decimal? BasicSalary,
    PaymentMethod PaymentMethod,
    string Currency,
    bool CanEdit
);

/// <summary>
/// <c>GET /api/v1/job-offers/{id}/pay</c>: reads an offer's basic salary and payment method
/// (HIRE-21, COMP-21).
/// </summary>
public static class GetJobOfferPay
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}/pay", Handle)
            .WithName(nameof(GetJobOfferPay))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Ok<JobOfferPayResponse>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var offer = await db.Set<JobOffer>()
            .AsNoTracking()
            .SingleOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        var hired = await db.Set<Candidate>()
            .AsNoTracking()
            .Where(c => c.Id == offer.CandidateId)
            .Select(c => c.HiredEmployeeId != null)
            .SingleAsync(ct);
        var currency = await db
            .CurrentOrganization.AsNoTracking()
            .Select(o => o.Currency)
            .SingleAsync(ct);

        return TypedResults.Ok(
            new JobOfferPayResponse(
                offer.Id,
                offer.BasicSalary,
                offer.PaymentMethod,
                currency,
                CanEdit: !hired && offer.Status == JobOfferStatus.Draft
            )
        );
    }
}

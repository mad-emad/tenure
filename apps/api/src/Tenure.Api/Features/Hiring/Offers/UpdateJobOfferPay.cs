using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Offers;

/// <summary>
/// <c>PUT /api/v1/job-offers/{id}/pay</c>: a holder of the compensation permission sets a Draft
/// offer's basic salary and payment method (HIRE-20, HIRE-21, HIRE-22, ACT-05).
/// </summary>
public static class UpdateJobOfferPay
{
    public sealed record Request
    {
        public decimal? BasicSalary { get; init; }

        [Required]
        public PaymentMethod PaymentMethod { get; init; } = PaymentMethod.BankTransfer;
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}/pay", Handle)
            .WithName(nameof(UpdateJobOfferPay))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Ok<JobOfferPayResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        RowLocks locks,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        if (!Enum.IsDefined(request.PaymentMethod))
        {
            throw new InvalidRequestException("paymentMethod", "Choose a valid payment method.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var candidateId = await db.Set<JobOffer>()
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => (Guid?)o.CandidateId)
            .SingleOrDefaultAsync(ct)
            ?? throw new DomainException(CommonErrors.NotFound);

        await locks.LockAsync<Candidate>(candidateId, ct);
        var candidate = await db.RequireAsync<Candidate>(candidateId, ct);
        candidate.EnsureNotHired();
        var offer = await db.RequireAsync<JobOffer>(id, ct);

        List<FieldChange> changes = [];
        if (offer.BasicSalary != request.BasicSalary)
        {
            // ACT-05: pay values never appear in the audit trail.
            changes.Add(new FieldChange("basicSalary", null, null, Sensitive: true));
        }

        if (offer.PaymentMethod != request.PaymentMethod)
        {
            changes.Add(new FieldChange("paymentMethod", null, null, Sensitive: true));
        }

        offer.SetPay(request.BasicSalary, request.PaymentMethod);

        if (changes.Count > 0)
        {
            activity.Record(ActivityAction.Updated, offer, new ActivityDetails(changes));
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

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
                CanEdit: true
            )
        );
    }
}

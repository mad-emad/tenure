using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Offers;

/// <summary>
/// <c>POST /api/v1/candidates/{id}/offer</c>: an Admin creates the candidate's draft job offer
/// (HIRE-05, HIRE-20, HIRE-21, HIRE-22). At most one offer exists per candidate.
/// </summary>
public static class CreateJobOffer
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/offer", Handle)
            .WithName(nameof(CreateJobOffer))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<JobOfferResponse>> Handle(
        Guid id,
        JobOfferInput request,
        AppDbContext db,
        RowLocks locks,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await request.ValidateAsync(db, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Candidate>(id, ct);
        var candidate = await db.RequireAsync<Candidate>(id, ct);
        candidate.EnsureNotHired();

        if (await db.Set<JobOffer>().AnyAsync(o => o.CandidateId == id, ct))
        {
            throw DomainException.Taken("candidateId");
        }

        var offer = new JobOffer(
            candidate.Id,
            request.JobTitle,
            request.CompanyId,
            request.DepartmentId,
            request.JoiningDate,
            request.ValidUntil
        );
        offer.Change(
            request.JobTitle,
            request.CompanyId,
            request.DepartmentId,
            request.WorkType,
            request.TimeType,
            request.JoiningDate,
            request.ValidUntil
        );
        db.Add(offer);
        activity.Record(
            ActivityAction.Created,
            offer,
            new ActivityDetails([
                new FieldChange("candidate", null, candidate.Name),
                new FieldChange("jobTitle", null, offer.JobTitle),
            ])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var response = (
            await CandidateDetailResponse.LoadOfferByIdAsync(db, access, offer.Id, clock.Today, ct)
        )!;
        return TypedResults.Created($"/api/v1/job-offers/{offer.Id}", response);
    }
}

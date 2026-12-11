using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Offers;

/// <summary>
/// <c>POST /api/v1/job-offers/{id}/respond</c>: an Admin records the candidate's answer
/// (Accepted or Rejected) once while the offer is Released and not expired (HIRE-24, HIRE-25).
/// </summary>
public static class RecordJobOfferAnswer
{
    public sealed record Request
    {
        [Required]
        public required bool Accepted { get; init; }

        [StringLength(JobOffer.ResponseNoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/respond", Handle)
            .WithName(nameof(RecordJobOfferAnswer))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<JobOfferResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        RowLocks locks,
        CurrentUser user,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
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

        offer.RecordAnswer(request.Accepted, user.EmployeeId, clock.Now, clock.Today, request.Note);
        activity.Record(
            request.Accepted ? ActivityAction.Accepted : ActivityAction.Declined,
            offer,
            new ActivityDetails(
                [new FieldChange("candidate", null, candidate.Name)],
                Note: request.Accepted ? null : offer.ResponseNote
            )
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var response = (
            await CandidateDetailResponse.LoadOfferByIdAsync(db, access, offer.Id, clock.Today, ct)
        )!;
        return TypedResults.Ok(response);
    }
}

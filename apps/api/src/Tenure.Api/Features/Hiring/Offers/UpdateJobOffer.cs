using System.Globalization;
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
/// <c>PUT /api/v1/job-offers/{id}</c>: an Admin edits a Draft job offer's non-pay terms without
/// touching its pay (HIRE-05, HIRE-21, HIRE-22, HIRE-27).
/// </summary>
public static class UpdateJobOffer
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateJobOffer))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<JobOfferResponse>> Handle(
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

        var changes = CollectChanges(offer, request);
        offer.Change(
            request.JobTitle,
            request.CompanyId,
            request.DepartmentId,
            request.WorkType,
            request.TimeType,
            request.JoiningDate,
            request.ValidUntil
        );

        if (changes.Count > 0)
        {
            activity.Record(
                ActivityAction.Updated,
                offer,
                new ActivityDetails(await ReferenceNames.NamedAsync(db, changes, ct))
            );
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var response = (
            await CandidateDetailResponse.LoadOfferByIdAsync(db, access, offer.Id, clock.Today, ct)
        )!;
        return TypedResults.Ok(response);
    }

    private static List<FieldChange> CollectChanges(JobOffer offer, JobOfferInput request)
    {
        List<FieldChange> changes = [];
        AddChange(changes, "jobTitle", offer.JobTitle, request.JobTitle);
        AddChange(changes, "companyId", offer.CompanyId.ToString(), request.CompanyId.ToString());
        AddChange(
            changes,
            "departmentId",
            offer.DepartmentId?.ToString(),
            request.DepartmentId?.ToString()
        );
        AddChange(changes, "workType", offer.WorkType.ToString(), request.WorkType.ToString());
        AddChange(changes, "timeType", offer.TimeType.ToString(), request.TimeType.ToString());
        AddChange(
            changes,
            "joiningDate",
            offer.JoiningDate.ToString("O", CultureInfo.InvariantCulture),
            request.JoiningDate.ToString("O", CultureInfo.InvariantCulture)
        );
        AddChange(
            changes,
            "validUntil",
            offer.ValidUntil.ToString("O", CultureInfo.InvariantCulture),
            request.ValidUntil.ToString("O", CultureInfo.InvariantCulture)
        );
        return changes;
    }

    private static void AddChange(List<FieldChange> changes, string field, string? from, string? to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }
}

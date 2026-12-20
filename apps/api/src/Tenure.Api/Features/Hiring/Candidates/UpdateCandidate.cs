using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Hiring.Candidates;

/// <summary><c>PUT /api/v1/candidates/{id}</c>: an Admin edits a candidate who is not hired (HIRE-01, HIRE-05).</summary>
public static class UpdateCandidate
{
    public sealed record Request
    {
        [Required, StringLength(Candidate.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(HiringRules.MaxEmailLength), EmailAddress]
        public required string Email
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(Candidate.PhoneMaxLength)]
        public string? Phone
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(Candidate.JobTitleMaxLength)]
        public required string JobTitle
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public Guid? DepartmentId { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateCandidate))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<CandidateResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        RowLocks locks,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // HIRE-05, HIRE-44: lock the candidate row and re-read it, so this waits for a concurrent
        // "Hire" and then refuses a now-hired candidate instead of changing it.
        await locks.LockAsync<Candidate>(id, ct);
        var candidate = await db.RequireAsync<Candidate>(id, ct);
        candidate.EnsureNotHired();

        var department = request.DepartmentId is { } departmentId
            ? await db.RequireReferenceAsync<Department>(departmentId, "departmentId", ct)
            : null;

        var phone = request.Phone ?? "";
        var changes = CollectChanges(candidate, request, phone);
        if (changes.Count > 0)
        {
            candidate.Change(request.Name, request.Email, phone, request.JobTitle, department?.Id);
            activity.Record(
                ActivityAction.Updated,
                candidate,
                new ActivityDetails(await ReferenceNames.NamedAsync(db, changes, ct))
            );
            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
        var stage = await ResolveStageAsync(db, candidate, clock.Today, ct);
        return TypedResults.Ok(
            new CandidateResponse(
                candidate.Id,
                candidate.Name,
                candidate.Email,
                candidate.Phone,
                candidate.JobTitle,
                department is null ? null : new NamedReference(department.Id, department.Name),
                stage,
                candidate.CreatedAt,
                candidate.UpdatedAt
            )
        );
    }

    private static List<FieldChange> CollectChanges(
        Candidate candidate,
        Request request,
        string phone
    )
    {
        List<FieldChange> changes = [];
        AddChange(changes, "name", candidate.Name, request.Name);
        AddChange(changes, "email", candidate.Email, request.Email);
        AddChange(changes, "phone", candidate.Phone, phone);
        AddChange(changes, "jobTitle", candidate.JobTitle, request.JobTitle);
        AddChange(
            changes,
            "departmentId",
            candidate.DepartmentId?.ToString(),
            request.DepartmentId?.ToString()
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

    private static async Task<CandidateStage> ResolveStageAsync(
        AppDbContext db,
        Candidate candidate,
        DateOnly today,
        CancellationToken ct
    )
    {
        var offer = await db.Set<JobOffer>()
            .AsNoTracking()
            .Where(o => o.CandidateId == candidate.Id)
            .Select(o => new { o.Status, o.ValidUntil })
            .SingleOrDefaultAsync(ct);
        var hasTasks = await db.Set<CandidateTask>()
            .AnyAsync(t => t.CandidateId == candidate.Id, ct);
        return HiringRules.StageOf(
            candidate.HiredEmployeeId,
            offer?.Status,
            offer?.ValidUntil,
            hasTasks,
            today
        );
    }
}

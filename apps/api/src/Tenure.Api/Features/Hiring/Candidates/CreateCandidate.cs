using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Hiring.Candidates;

/// <summary><c>POST /api/v1/candidates</c>: an Admin creates a candidate (HIRE-01, HIRE-02).</summary>
public static class CreateCandidate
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
            .MapPost("", Handle)
            .WithName(nameof(CreateCandidate))
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<CandidateResponse>> Handle(
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        Department? department = null;
        if (request.DepartmentId is { } departmentId)
        {
            department = await db.RequireReferenceAsync<Department>(
                departmentId,
                "departmentId",
                ct
            );
        }

        var candidate = new Candidate(
            request.Name,
            request.Email,
            request.Phone,
            request.JobTitle,
            department?.Id
        );
        db.Add(candidate);
        activity.Record(ActivityAction.Created, candidate);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/candidates/{candidate.Id}",
            new CandidateResponse(
                candidate.Id,
                candidate.Name,
                candidate.Email,
                candidate.Phone,
                candidate.JobTitle,
                department is null ? null : new NamedReference(department.Id, department.Name),
                CandidateStage.NotStarted,
                candidate.CreatedAt,
                candidate.UpdatedAt
            )
        );
    }
}

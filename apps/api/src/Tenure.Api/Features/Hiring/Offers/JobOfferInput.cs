using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Hiring.Offers;

/// <summary>
/// Shared non-pay terms for creating or updating a job offer (HIRE-20, HIRE-21, AUTHZ-34). Basic
/// salary and payment method are never accepted here; they live exclusively on
/// <c>/api/v1/job-offers/{id}/pay</c>.
/// </summary>
public sealed record JobOfferInput
{
    [Required, StringLength(JobOffer.JobTitleMaxLength, MinimumLength = 1)]
    public required string JobTitle
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [Required]
    public required Guid CompanyId { get; init; }

    public Guid? DepartmentId { get; init; }

    [Required]
    public WorkType WorkType { get; init; } = WorkType.Permanent;

    [Required]
    public TimeType TimeType { get; init; } = TimeType.FullTime;

    [Required]
    public required DateOnly JoiningDate { get; init; }

    [Required]
    public required DateOnly ValidUntil { get; init; }

    public async Task ValidateAsync(AppDbContext db, CancellationToken ct)
    {
        if (!Enum.IsDefined(WorkType))
        {
            throw new InvalidRequestException("workType", "Choose a valid work type.");
        }

        if (!Enum.IsDefined(TimeType))
        {
            throw new InvalidRequestException("timeType", "Choose a valid time type.");
        }

        await db.RequireReferenceAsync<Company>(CompanyId, "companyId", ct);
        if (DepartmentId is { } departmentId)
        {
            await db.RequireReferenceAsync<Department>(departmentId, "departmentId", ct);
        }
    }
}

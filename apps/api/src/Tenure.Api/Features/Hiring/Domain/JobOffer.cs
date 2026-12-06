using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Hiring.Domain;

/// <summary>
/// The offer made to a candidate, at most one per candidate. Its terms become the new employee's
/// on "Hire" (03-data-model.md DM-122, DM-163).
/// </summary>
public sealed class JobOffer : ITenantOwned, IAudited, IHasStatus
{
    public const int JobTitleMaxLength = 100;
    public const int ResponseNoteMaxLength = 500;

    private JobOffer() { } // for EF Core

    public JobOffer(
        Guid candidateId,
        string jobTitle,
        Guid companyId,
        Guid? departmentId,
        DateOnly joiningDate,
        DateOnly validUntil
    )
    {
        Id = Guid.CreateVersion7();
        CandidateId = candidateId;
        JobTitle = jobTitle;
        CompanyId = companyId;
        DepartmentId = departmentId;
        JoiningDate = joiningDate;
        ValidUntil = validUntil;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid CandidateId { get; private set; }
    public string JobTitle { get; private set; } = "";
    public Guid CompanyId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public WorkType WorkType { get; private set; } = WorkType.Permanent;
    public TimeType TimeType { get; private set; } = TimeType.FullTime;
    public DateOnly JoiningDate { get; private set; }

    /// <summary>Last day the candidate's answer can be recorded.</summary>
    public DateOnly ValidUntil { get; private set; }

    /// <summary>Visible only to holders of the compensation permission (HIRE-21).</summary>
    public decimal? BasicSalary { get; private set; }

    public PaymentMethod PaymentMethod { get; private set; } = PaymentMethod.BankTransfer;
    public JobOfferStatus Status { get; private set; } = JobOfferStatus.Draft;
    public DateTimeOffset? ReleasedAt { get; private set; }
    public Guid? ReleasedBy { get; private set; }
    public DateTimeOffset? RespondedAt { get; private set; }
    public Guid? ResponseRecordedBy { get; private set; }

    /// <summary>The candidate's reason, when they decline.</summary>
    public string ResponseNote { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}

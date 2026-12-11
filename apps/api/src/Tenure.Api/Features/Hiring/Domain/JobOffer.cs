using Tenure.Api.Common.Errors;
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

    /// <summary>Derived expiry (HIRE-24): Released past the validity date.</summary>
    public bool IsExpired(DateOnly today) => HiringRules.IsOfferExpired(Status, ValidUntil, today);

    /// <summary>Only Draft offers may be edited or have documents attached/removed (HIRE-22, HIRE-27).</summary>
    public void EnsureDraft()
    {
        if (Status != JobOfferStatus.Draft)
        {
            throw DomainException.StateChanged(Status);
        }
    }

    /// <summary>Updates non-pay offer terms while Draft (HIRE-20, HIRE-21, HIRE-22).</summary>
    public void Change(
        string jobTitle,
        Guid companyId,
        Guid? departmentId,
        WorkType workType,
        TimeType timeType,
        DateOnly joiningDate,
        DateOnly validUntil
    )
    {
        EnsureDraft();
        JobTitle = jobTitle;
        CompanyId = companyId;
        DepartmentId = departmentId;
        WorkType = workType;
        TimeType = timeType;
        JoiningDate = joiningDate;
        ValidUntil = validUntil;
    }

    /// <summary>Sets the offer's pay terms while Draft (HIRE-20, HIRE-21, HIRE-22).</summary>
    public void SetPay(decimal? basicSalary, PaymentMethod paymentMethod)
    {
        EnsureDraft();
        if (basicSalary is { } amount)
        {
            if (amount < 0m || amount > HiringRules.MaxMoneyAmount)
            {
                throw new InvalidRequestException(
                    "basicSalary",
                    "Basic salary must be between 0 and 9,999,999,999.99."
                );
            }

            if (!HiringRules.HasAtMostTwoDecimals(amount))
            {
                throw new InvalidRequestException("basicSalary", "Use at most two decimals.");
            }
        }

        BasicSalary = basicSalary;
        PaymentMethod = paymentMethod;
    }

    /// <summary>
    /// Draft -> Released (HIRE-23): allowed only when today &lt;= validity date &lt;= joining date.
    /// </summary>
    public void Release(Guid actorId, DateTimeOffset at, DateOnly today)
    {
        EnsureDraft();
        if (ValidUntil < today)
        {
            throw new InvalidRequestException(
                "validUntil",
                "The offer validity date must be today or later."
            );
        }

        if (JoiningDate < ValidUntil)
        {
            throw new InvalidRequestException(
                "joiningDate",
                "The joining date must be on or after the offer validity date."
            );
        }

        Status = JobOfferStatus.Released;
        ReleasedAt = at;
        ReleasedBy = actorId;
    }

    /// <summary>
    /// Released -> Accepted or Rejected, recorded once while not expired (HIRE-24, HIRE-25).
    /// </summary>
    public void RecordAnswer(
        bool accepted,
        Guid actorId,
        DateTimeOffset at,
        DateOnly today,
        string? note
    )
    {
        if (Status != JobOfferStatus.Released)
        {
            throw DomainException.StateChanged(Status);
        }

        if (IsExpired(today))
        {
            throw DomainException.StateChanged("expired");
        }

        Status = accepted ? JobOfferStatus.Accepted : JobOfferStatus.Rejected;
        RespondedAt = at;
        ResponseRecordedBy = actorId;
        ResponseNote = accepted ? "" : (note ?? "");
    }
}

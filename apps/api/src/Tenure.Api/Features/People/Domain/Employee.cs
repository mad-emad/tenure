using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.People.Domain;

/// <summary>
/// A person employed by the organization (03-data-model.md DM-40). This is the core the platform
/// needs (identity, company, reporting line, employment dates); the schema package completes the
/// remaining columns.
/// </summary>
public sealed class Employee : ITenantOwned, IAudited
{
    public const int EmployeeNumberMaxLength = 30;
    public const int NameMaxLength = 100;
    public const int JobTitleMaxLength = 100;

    private Employee() { } // for EF Core

    public Employee(
        Guid id,
        string employeeNumber,
        string name,
        Guid companyId,
        DateOnly joiningDate
    )
    {
        Id = id;
        EmployeeNumber = employeeNumber;
        Name = name;
        CompanyId = companyId;
        JoiningDate = joiningDate;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string EmployeeNumber { get; private set; } = "";
    public string Name { get; private set; } = "";
    public Guid CompanyId { get; private set; }
    public Guid? ReportingManagerId { get; private set; }
    public string JobTitle { get; private set; } = "";
    public DateOnly JoiningDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public EmploymentEndReason? EndReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Ended: an end date that has passed (DM-41).</summary>
    public bool HasEnded(DateOnly today) => EndDate is { } end && end < today;

    /// <summary>Records the last day of employment; the Exits module decides when (DM-41).</summary>
    public void EndEmployment(DateOnly endDate, EmploymentEndReason reason)
    {
        EndDate = endDate;
        EndReason = reason;
    }

    /// <summary>Sets the direct reporting manager; the People module checks cycles first (DM-152).</summary>
    public void ReportTo(Employee? manager) => ReportingManagerId = manager?.Id;
}

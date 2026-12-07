using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.People.Domain;

/// <summary>
/// A person employed by the organization, with their employment record and private details
/// (03-data-model.md DM-40). Pay is not here: it is in <c>PayStructure</c> (DM-70). The lifecycle
/// state is derived, never stored (DM-41).
/// </summary>
public sealed class Employee : ITenantOwned, IAudited
{
    public const int EmployeeNumberMaxLength = 30;
    public const int NameMaxLength = 100;
    public const int JobTitleMaxLength = 100;
    public const int WorkLocationMaxLength = 100;
    public const int NationalityMaxLength = 100;
    public const int EmailMaxLength = 256;
    public const int PhoneMaxLength = 30;
    public const int AddressMaxLength = 200;
    public const int EmergencyContactNameMaxLength = 100;
    public const int EmergencyContactRelationMaxLength = 100;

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
    public Guid? DepartmentId { get; private set; }
    public Guid? ReportingManagerId { get; private set; }
    public string JobTitle { get; private set; } = "";
    public WorkType WorkType { get; private set; } = WorkType.Permanent;
    public TimeType TimeType { get; private set; } = TimeType.FullTime;
    public string WorkLocation { get; private set; } = "";
    public DateOnly JoiningDate { get; private set; }
    public NoticePeriod NoticePeriod { get; private set; } = NoticePeriod.None;
    public DateOnly? EndDate { get; private set; }
    public EmploymentEndReason? EndReason { get; private set; }

    // Private details (DM-40 field groups).
    public Gender? Gender { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public string Nationality { get; private set; } = "";
    public MaritalStatus? MaritalStatus { get; private set; }

    // Contact details and emergency contact; the person may edit their own.
    public string PersonalEmail { get; private set; } = "";
    public string Phone { get; private set; } = "";
    public string Address { get; private set; } = "";
    public string EmergencyContactName { get; private set; } = "";
    public string EmergencyContactPhone { get; private set; } = "";
    public string EmergencyContactRelation { get; private set; } = "";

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

    /// <summary>Sets the department, or none (ORG-22).</summary>
    public void AssignDepartment(Guid? departmentId) => DepartmentId = departmentId;

    /// <summary>Sets the direct reporting manager; the People module checks cycles first (DM-152).</summary>
    public void ReportTo(Employee? manager) => ReportingManagerId = manager?.Id;

    /// <summary>Sets the direct reporting manager by id, after the cycle and ended checks (ORG-31, ORG-32).</summary>
    public void ReportTo(Guid? managerId) => ReportingManagerId = managerId;

    public void Rename(string name) => Name = name;

    /// <summary>The employment fields an Admin edits (PPL-02, PPL-04); the number never changes (PPL-12).</summary>
    public void ChangeEmployment(
        Guid companyId,
        string jobTitle,
        DateOnly joiningDate,
        WorkType workType,
        TimeType timeType,
        NoticePeriod noticePeriod,
        string workLocation
    )
    {
        CompanyId = companyId;
        JobTitle = jobTitle;
        JoiningDate = joiningDate;
        WorkType = workType;
        TimeType = timeType;
        NoticePeriod = noticePeriod;
        WorkLocation = workLocation;
    }

    /// <summary>The private details only an Admin changes (PPL-02).</summary>
    public void ChangePersonalDetails(
        Gender? gender,
        DateOnly? dateOfBirth,
        string nationality,
        MaritalStatus? maritalStatus
    )
    {
        Gender = gender;
        DateOfBirth = dateOfBirth;
        Nationality = nationality;
        MaritalStatus = maritalStatus;
    }

    /// <summary>Contact details and emergency contact: the fields the person may edit themself (PPL-03).</summary>
    public void ChangeContactDetails(
        string phone,
        string personalEmail,
        string address,
        string emergencyContactName,
        string emergencyContactPhone,
        string emergencyContactRelation
    )
    {
        Phone = phone;
        PersonalEmail = personalEmail;
        Address = address;
        EmergencyContactName = emergencyContactName;
        EmergencyContactPhone = emergencyContactPhone;
        EmergencyContactRelation = emergencyContactRelation;
    }

    /// <summary>Clears an end date that is still in the future (PPL-84).</summary>
    public void ClearEndDate()
    {
        EndDate = null;
        EndReason = null;
    }

    /// <summary>
    /// Rehires an Ended person from a new joining date: the end is cleared, the number, account and
    /// history stay (PPL-85).
    /// </summary>
    public void Reactivate(DateOnly joiningDate)
    {
        EndDate = null;
        EndReason = null;
        JoiningDate = joiningDate;
    }
}

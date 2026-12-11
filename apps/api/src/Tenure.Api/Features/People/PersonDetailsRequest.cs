using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People;

/// <summary>
/// The person fields an Admin sets on "Add person" and "Edit person" (PPL-02, PPL-30), with their
/// limits. The work email, account kind, access and pay are not here: each has its own endpoint
/// (AUTHZ-31).
/// </summary>
public abstract record PersonDetailsRequest
{
    [Required, StringLength(Employee.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public required Guid CompanyId { get; init; }

    public Guid? DepartmentId { get; init; }

    public Guid? ReportingManagerId { get; init; }

    [StringLength(Employee.JobTitleMaxLength)]
    public string? JobTitle
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public required DateOnly JoiningDate { get; init; }

    public WorkType WorkType { get; init; } = WorkType.Permanent;

    public TimeType TimeType { get; init; } = TimeType.FullTime;

    public NoticePeriod NoticePeriod { get; init; } = NoticePeriod.None;

    [StringLength(Employee.WorkLocationMaxLength)]
    public string? WorkLocation
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public Gender? Gender { get; init; }

    public DateOnly? DateOfBirth { get; init; }

    [StringLength(Employee.NationalityMaxLength)]
    public string? Nationality
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public MaritalStatus? MaritalStatus { get; init; }

    [StringLength(Employee.PhoneMaxLength), RegularExpression(PeopleRules.PhonePattern)]
    public string? Phone
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(PeopleRules.PersonalEmailMaxLength), EmailAddress]
    public string? PersonalEmail
    {
        get;
        init => field = PeopleRules.OptionalEmail(value);
    }

    [StringLength(Employee.AddressMaxLength)]
    public string? Address
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Employee.EmergencyContactNameMaxLength)]
    public string? EmergencyContactName
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Employee.PhoneMaxLength), RegularExpression(PeopleRules.PhonePattern)]
    public string? EmergencyContactPhone
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Employee.EmergencyContactRelationMaxLength)]
    public string? EmergencyContactRelation
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public PersonFields ToFields(string workEmail) =>
        new()
        {
            Name = Name,
            WorkEmail = workEmail,
            CompanyId = CompanyId,
            DepartmentId = DepartmentId,
            ReportingManagerId = ReportingManagerId,
            JobTitle = JobTitle ?? "",
            JoiningDate = JoiningDate,
            WorkType = WorkType,
            TimeType = TimeType,
            NoticePeriod = NoticePeriod,
            WorkLocation = WorkLocation ?? "",
            Gender = Gender,
            DateOfBirth = DateOfBirth,
            Nationality = Nationality ?? "",
            MaritalStatus = MaritalStatus,
            Phone = Phone ?? "",
            PersonalEmail = PersonalEmail ?? "",
            Address = Address ?? "",
            EmergencyContactName = EmergencyContactName ?? "",
            EmergencyContactPhone = EmergencyContactPhone ?? "",
            EmergencyContactRelation = EmergencyContactRelation ?? "",
        };
}

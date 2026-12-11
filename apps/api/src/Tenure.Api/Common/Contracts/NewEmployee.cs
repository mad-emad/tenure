using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Common.Contracts;

/// <summary>Every non-pay field a new person may be given (PPL-02, PPL-30).</summary>
public sealed record PersonFields
{
    public required string Name { get; init; }
    public required string WorkEmail { get; init; }
    public required Guid CompanyId { get; init; }
    public Guid? DepartmentId { get; init; }
    public Guid? ReportingManagerId { get; init; }
    public string JobTitle { get; init; } = "";
    public required DateOnly JoiningDate { get; init; }
    public WorkType WorkType { get; init; } = WorkType.Permanent;
    public TimeType TimeType { get; init; } = TimeType.FullTime;
    public NoticePeriod NoticePeriod { get; init; } = NoticePeriod.None;
    public string WorkLocation { get; init; } = "";
    public Gender? Gender { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public string Nationality { get; init; } = "";
    public MaritalStatus? MaritalStatus { get; init; }
    public string Phone { get; init; } = "";
    public string PersonalEmail { get; init; } = "";
    public string Address { get; init; } = "";
    public string EmergencyContactName { get; init; } = "";
    public string EmergencyContactPhone { get; init; } = "";
    public string EmergencyContactRelation { get; init; } = "";
}

public sealed record NewEmployee(
    PersonFields Fields,
    Guid ShiftId,
    decimal? BasicSalary = null,
    PaymentMethod PaymentMethod = PaymentMethod.BankTransfer,
    bool SendInvitation = false
);

public sealed record CreatedEmployee(Guid Id, string EmployeeNumber, PendingLink? Invitation);

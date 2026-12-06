namespace Tenure.Api.Common.Contracts;

/// <summary>
/// What <see cref="IEmployeeDirectory.CreateEmployeeAsync"/> needs to create a person (Hiring's
/// "Hire", 02-rules/hiring.md). Every id has already been resolved in the organization.
/// </summary>
public sealed record NewEmployee(
    string Name,
    string WorkEmail,
    Guid CompanyId,
    Guid? DepartmentId,
    string JobTitle,
    DateOnly JoiningDate,
    Guid? ReportingManagerId,
    Guid ShiftId,
    decimal? BasicSalary
);

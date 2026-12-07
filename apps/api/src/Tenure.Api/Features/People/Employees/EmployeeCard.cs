namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// The directory card, the one level of a person anyone signed in may read (PPL-60,
/// 04-security.md AUTHZ-28): exactly these fields.
/// </summary>
public sealed record EmployeeCard(
    Guid Id,
    string Name,
    string JobTitle,
    string? DepartmentName,
    string WorkEmail,
    string? PictureUrl
);

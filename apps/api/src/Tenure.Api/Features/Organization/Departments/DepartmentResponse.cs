using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Departments;

/// <summary>One department, as reading, creating and editing it return it.</summary>
public sealed record DepartmentResponse(Guid Id, string Name, string Description)
{
    public static DepartmentResponse From(Department d) => new(d.Id, d.Name, d.Description);
}

using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Organization.Departments;

namespace Tenure.Api.Features.Organization;

/// <summary>
/// The Organization module's services and route groups: the only place its routes are composed
/// (05-architecture.md API-05). The module's other groups (companies, settings, the About page,
/// the org chart) are added here.
/// </summary>
public sealed class OrganizationEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<IDemoSeed, OrganizationDemoSeed>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var departments = app.MapApiGroup("departments", tag: "organization");
        ListDepartments.Map(departments);
        ListDepartmentOptions.Map(departments);
        GetDepartment.Map(departments);
        CreateDepartment.Map(departments);
        UpdateDepartment.Map(departments);
        DeleteDepartment.Map(departments);
    }
}

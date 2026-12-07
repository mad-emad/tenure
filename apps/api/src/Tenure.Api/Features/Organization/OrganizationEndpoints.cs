using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Organization.About;
using Tenure.Api.Features.Organization.Companies;
using Tenure.Api.Features.Organization.Departments;
using Tenure.Api.Features.Organization.OrgChart;
using Tenure.Api.Features.Organization.Settings;

namespace Tenure.Api.Features.Organization;

/// <summary>
/// The Organization module's services and route groups: the only place its routes are composed
/// (05-architecture.md API-05, the prefixes of API-56).
/// </summary>
public sealed class OrganizationEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<IDemoSeed, OrganizationDemoSeed>();
        services.AddScoped<OrganizationImages>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var settings = app.MapApiGroup("organization", tag: "organization");
        GetOrganizationSettings.Map(settings);
        UpdateOrganizationSettings.Map(settings);
        ReplaceOrganizationLogo.Map(settings);
        RemoveOrganizationLogo.Map(settings);

        var companies = app.MapApiGroup("companies", tag: "organization");
        ListCompanies.Map(companies);
        ListCompanyOptions.Map(companies);
        ExportCompanies.Map(companies);
        GetCompany.Map(companies);
        CreateCompany.Map(companies);
        UpdateCompany.Map(companies);
        DeleteCompany.Map(companies);
        ReplaceCompanyLogo.Map(companies);
        RemoveCompanyLogo.Map(companies);

        var departments = app.MapApiGroup("departments", tag: "organization");
        ListDepartments.Map(departments);
        ListDepartmentOptions.Map(departments);
        GetDepartment.Map(departments);
        CreateDepartment.Map(departments);
        UpdateDepartment.Map(departments);
        DeleteDepartment.Map(departments);
        AssignPeopleToDepartment.Map(departments);

        var orgChart = app.MapApiGroup("org-chart", tag: "organization");
        GetOrgChart.Map(orgChart);

        var about = app.MapApiGroup("about", tag: "organization");
        GetAbout.Map(about);
        UpdateAbout.Map(about);
        ReplaceAboutHeroImage.Map(about);
        RemoveAboutHeroImage.Map(about);
        CreateMilestone.Map(about);
        UpdateMilestone.Map(about);
        DeleteMilestone.Map(about);
        ReplaceMilestoneImage.Map(about);
        RemoveMilestoneImage.Map(about);
        CreateBoardMember.Map(about);
        UpdateBoardMember.Map(about);
        DeleteBoardMember.Map(about);
        ReplaceBoardMemberPicture.Map(about);
        RemoveBoardMemberPicture.Map(about);
    }
}

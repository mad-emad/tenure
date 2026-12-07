using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.People.EmployeeImports;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Features.People.Profile;
using Tenure.Api.Features.People.RecordComments;

namespace Tenure.Api.Features.People;

/// <summary>
/// The People module's services and route groups (05-architecture.md API-05, §5.2): employees,
/// the employee import, record comments and the caller's own profile.
/// </summary>
public sealed class PeopleEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<PeopleGuards>();
        services.AddScoped<PersonWriter>();
        services.AddScoped<LinkIssuer>();
        services.AddScoped<RecordCommentWriter>();
        services.AddScoped<ImportPlanner>();
        services.AddScoped<ImportApplier>();
        services.AddScoped<IEmployeeDirectory, EmployeeDirectory>();
        services.AddScoped<IDemoSeed, PeopleDemoSeed>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var employees = app.MapApiGroup("employees", tag: "people");
        ListEmployees.Map(employees);
        ListDirectory.Map(employees);
        ExportEmployees.Map(employees);
        GetEmployee.Map(employees);
        GetEmployeeProfile.Map(employees);
        CreateEmployee.Map(employees);
        UpdateEmployee.Map(employees);
        ListPersonFormOptions.Map(employees);
        ChangeWorkEmail.Map(employees);
        ChangeAccountKind.Map(employees);
        SetCompensationHolder.Map(employees);
        SendInvitation.Map(employees);
        SendInvitations.Map(employees);
        IssuePasswordResetLink.Map(employees);
        CancelInvitation.Map(employees);
        EndEmployment.Map(employees);
        ClearEndDate.Map(employees);
        ReactivateEmployee.Map(employees);
        SuspendAccess.Map(employees);
        RestoreAccess.Map(employees);

        var imports = app.MapApiGroup("employee-imports", tag: "people");
        GetImportTemplate.Map(imports);
        PreviewEmployeeImport.Map(imports);
        CommitEmployeeImport.Map(imports);
        imports.MapJsonRefusal("POST", "/preview", Policies.Admin);
        imports.MapJsonRefusal("POST", "", Policies.Admin);

        var comments = app.MapApiGroup("record-comments", tag: "people");
        ListRecordComments.Map(comments);
        CreateRecordComment.Map(comments);
        UpdateRecordComment.Map(comments);
        DeleteRecordComment.Map(comments);

        var profile = app.MapApiGroup("me/profile", tag: "people");
        GetMyProfile.Map(profile);
        UpdateMyProfile.Map(profile);
        ChangeMyPicture.Map(profile);
        RemoveMyPicture.Map(profile);
        profile.MapJsonRefusal("PUT", "/picture", Policies.SignedIn);
    }
}

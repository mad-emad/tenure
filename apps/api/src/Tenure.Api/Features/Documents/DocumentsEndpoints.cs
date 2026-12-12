using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Documents.DocumentFolders;
using Tenure.Api.Features.Documents.DocumentTypes;
using Tenure.Api.Features.Documents.EmployeeDocuments;
using Tenure.Api.Features.Documents.OrganizationDocuments;

namespace Tenure.Api.Features.Documents;

public sealed class DocumentsEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<DocumentVerification>();
        services.AddScoped<WaitingSteps>();
        services.AddScoped<IWaitingSteps>(sp => sp.GetRequiredService<WaitingSteps>());
        services.AddScoped<IDailyTask, DocumentsDailyTask>();
        services.AddScoped<IFileReadRule, EmployeeDocumentFileReadRule>();
        services.AddScoped<IFileReadRule, OrganizationDocumentFileReadRule>();
        services.AddScoped<IDemoSeed, DocumentsDemoSeed>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var folder = app.MapApiGroup("document-folders", "documents");
        CreateDocumentFolder.Map(folder);
        DeleteDocumentFolder.Map(folder);
        GetDocumentFolder.Map(folder);
        ListDocumentFolderOptions.Map(folder);
        ListDocumentFolders.Map(folder);
        UpdateDocumentFolder.Map(folder);
        var type = app.MapApiGroup("document-types", "documents");
        CreateDocumentType.Map(type);
        DeleteDocumentType.Map(type);
        GetDocumentType.Map(type);
        ListDocumentTypeOptions.Map(type);
        ListDocumentTypes.Map(type);
        UpdateDocumentType.Map(type);
        var employee = app.MapApiGroup("employee-documents", "documents");
        DeleteEmployeeDocument.Map(employee);
        GetEmployeeDocument.Map(employee);
        ListEmployeeDocuments.Map(employee);
        RejectEmployeeDocument.Map(employee);
        UploadEmployeeDocument.Map(employee);
        VerifyEmployeeDocument.Map(employee);
        var mine = app.MapApiGroup("me/documents", "documents");
        ListMyDocuments.Map(mine);
        var org = app.MapApiGroup("organization-documents", "documents");
        AddOrganizationDocumentFile.Map(org);
        CreateOrganizationDocument.Map(org);
        DeleteOrganizationDocument.Map(org);
        DeleteOrganizationDocumentFile.Map(org);
        ListOrganizationDocuments.Map(org);
        UpdateOrganizationDocument.Map(org);
    }
}

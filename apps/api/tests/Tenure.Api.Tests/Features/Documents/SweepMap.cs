using Tenure.Api.Common.Files;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Documents;

public sealed class DocumentsSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/organization-documents/{id}/files"] = typeof(StoredFile),
            ["/api/v1/document-folders"] = typeof(DocumentFolder),
            ["/api/v1/document-types"] = typeof(DocumentType),
            ["/api/v1/employee-documents"] = typeof(EmployeeDocument),
            ["/api/v1/organization-documents"] = typeof(OrganizationDocument),
        };
    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["documentFolderId"] = typeof(DocumentFolder),
            ["documentTypeId"] = typeof(DocumentType),
            ["documentTypeFieldId"] = typeof(DocumentTypeField),
        };
}

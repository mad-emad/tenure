using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Documents;

public sealed class DocumentsAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            new("POST", "/api/v1/document-folders", AccessWords.Admin),
            new("DELETE", "/api/v1/document-folders/{id:guid}", AccessWords.Admin),
            new("GET", "/api/v1/document-folders/{id:guid}", AccessWords.Any),
            new("GET", "/api/v1/document-folders/options", AccessWords.Any),
            new("GET", "/api/v1/document-folders", AccessWords.Any),
            new("PUT", "/api/v1/document-folders/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/document-types", AccessWords.Admin),
            new("DELETE", "/api/v1/document-types/{id:guid}", AccessWords.Admin),
            new("GET", "/api/v1/document-types/{id:guid}", AccessWords.Any),
            new("GET", "/api/v1/document-types/options", AccessWords.Any),
            new("GET", "/api/v1/document-types", AccessWords.Admin),
            new("PUT", "/api/v1/document-types/{id:guid}", AccessWords.Admin),
            new(
                "DELETE",
                "/api/v1/employee-documents/{id:guid}",
                AccessWords.Self | AccessWords.Admin
            ),
            new(
                "GET",
                "/api/v1/employee-documents/{id:guid}",
                AccessWords.Self | AccessWords.Admin
            ),
            new("GET", "/api/v1/employee-documents", AccessWords.Admin),
            new("POST", "/api/v1/employee-documents/{id:guid}/reject", AccessWords.Admin),
            new("POST", "/api/v1/employee-documents", AccessWords.Self | AccessWords.Admin),
            new("POST", "/api/v1/employee-documents/{id:guid}/verify", AccessWords.Admin),
            new("GET", "/api/v1/me/documents", AccessWords.Self),
            new("POST", "/api/v1/organization-documents/{id:guid}/files", AccessWords.Admin),
            new("POST", "/api/v1/organization-documents", AccessWords.Admin),
            new("DELETE", "/api/v1/organization-documents/{id:guid}", AccessWords.Admin),
            new(
                "DELETE",
                "/api/v1/organization-documents/{id:guid}/files/{fileId:guid}",
                AccessWords.Admin
            ),
            new("GET", "/api/v1/organization-documents", AccessWords.Any),
            new("PUT", "/api/v1/organization-documents/{id:guid}", AccessWords.Admin),
        ];
}

using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>The Organization module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class OrganizationAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            // Anyone signed in reads departments; only an Admin changes them (ORG-24).
            new("GET", "/api/v1/departments", AccessWords.Any),
            new("GET", "/api/v1/departments/options", AccessWords.Any),
            new("GET", "/api/v1/departments/{id:guid}", AccessWords.Any),
            new("POST", "/api/v1/departments", AccessWords.Admin),
            new("PUT", "/api/v1/departments/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/departments/{id:guid}", AccessWords.Admin),
        ];
}

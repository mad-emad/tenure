using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>The Organization module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class OrganizationAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            // Only an Admin reads and changes the organization's settings (ORG-07).
            new("GET", "/api/v1/organization", AccessWords.Admin),
            new("PUT", "/api/v1/organization", AccessWords.Admin),
            new("PUT", "/api/v1/organization/logo", AccessWords.Admin),
            new("DELETE", "/api/v1/organization/logo", AccessWords.Admin),
            // Anyone signed in reads company names and parents; the record is Admin-only (ORG-14).
            new("GET", "/api/v1/companies", AccessWords.Admin),
            new("GET", "/api/v1/companies/options", AccessWords.Any),
            new("GET", "/api/v1/companies/export", AccessWords.Admin),
            new("GET", "/api/v1/companies/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/companies", AccessWords.Admin),
            new("PUT", "/api/v1/companies/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/companies/{id:guid}", AccessWords.Admin),
            new("PUT", "/api/v1/companies/{id:guid}/logo", AccessWords.Admin),
            new("DELETE", "/api/v1/companies/{id:guid}/logo", AccessWords.Admin),
            // Anyone signed in reads departments; only an Admin changes them (ORG-24).
            new("GET", "/api/v1/departments", AccessWords.Any),
            new("GET", "/api/v1/departments/options", AccessWords.Any),
            new("GET", "/api/v1/departments/{id:guid}", AccessWords.Any),
            new("POST", "/api/v1/departments", AccessWords.Admin),
            new("PUT", "/api/v1/departments/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/departments/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/departments/{id:guid}/assign", AccessWords.Admin),
            // Anyone signed in opens the org chart (ORG-37).
            new("GET", "/api/v1/org-chart", AccessWords.Any),
            // Anyone signed in opens the About page; only an Admin edits any part (ORG-40).
            new("GET", "/api/v1/about", AccessWords.Any),
            new("PUT", "/api/v1/about", AccessWords.Admin),
            new("PUT", "/api/v1/about/hero-image", AccessWords.Admin),
            new("DELETE", "/api/v1/about/hero-image", AccessWords.Admin),
            new("POST", "/api/v1/about/milestones", AccessWords.Admin),
            new("PUT", "/api/v1/about/milestones/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/about/milestones/{id:guid}", AccessWords.Admin),
            new("PUT", "/api/v1/about/milestones/{id:guid}/image", AccessWords.Admin),
            new("DELETE", "/api/v1/about/milestones/{id:guid}/image", AccessWords.Admin),
            new("POST", "/api/v1/about/board-members", AccessWords.Admin),
            new("PUT", "/api/v1/about/board-members/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/about/board-members/{id:guid}", AccessWords.Admin),
            new("PUT", "/api/v1/about/board-members/{id:guid}/picture", AccessWords.Admin),
            new("DELETE", "/api/v1/about/board-members/{id:guid}/picture", AccessWords.Admin),
        ];
}

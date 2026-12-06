using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>The Organization module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class OrganizationAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

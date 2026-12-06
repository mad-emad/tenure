using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>The Compensation module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class CompensationAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

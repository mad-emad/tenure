using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Exits;

/// <summary>The Exits module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class ExitsAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

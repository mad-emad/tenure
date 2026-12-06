using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>The Demo module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class DemoAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

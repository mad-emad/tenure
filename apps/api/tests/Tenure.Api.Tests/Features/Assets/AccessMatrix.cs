using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Assets;

/// <summary>The Assets module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class AssetsAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

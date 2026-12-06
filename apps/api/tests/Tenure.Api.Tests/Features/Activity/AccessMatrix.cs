using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Activity;

/// <summary>The Activity module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class ActivityAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

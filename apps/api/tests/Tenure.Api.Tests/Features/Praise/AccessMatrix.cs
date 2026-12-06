using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Praise;

/// <summary>The Praise module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class PraiseAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

/// <summary>The Hiring module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class HiringAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

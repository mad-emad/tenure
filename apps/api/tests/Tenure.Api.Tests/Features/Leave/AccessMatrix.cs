using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Leave;

/// <summary>The Leave module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class LeaveAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

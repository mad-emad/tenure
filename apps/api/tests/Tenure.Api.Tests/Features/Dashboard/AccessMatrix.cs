using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Dashboard;

/// <summary>The Dashboard module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class DashboardAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

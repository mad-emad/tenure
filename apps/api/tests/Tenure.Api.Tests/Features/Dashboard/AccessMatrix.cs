using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Dashboard;

/// <summary>The Dashboard module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class DashboardAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            new("GET", "/api/v1/dashboard", AccessWords.Admin),
            new("GET", "/api/v1/me/home", AccessWords.Self),
            new("GET", "/api/v1/team/overview", AccessWords.Manager),
            new("GET", "/api/v1/team/waiting", AccessWords.Manager),
        ];
}

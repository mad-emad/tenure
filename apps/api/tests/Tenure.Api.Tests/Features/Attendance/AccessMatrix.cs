using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>The Attendance module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class AttendanceAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

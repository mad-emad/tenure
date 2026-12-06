using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Announcements;

/// <summary>The Announcements module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class AnnouncementsAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

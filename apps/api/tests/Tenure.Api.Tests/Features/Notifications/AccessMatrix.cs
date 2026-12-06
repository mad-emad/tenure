using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Notifications;

/// <summary>The Notifications module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class NotificationsAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

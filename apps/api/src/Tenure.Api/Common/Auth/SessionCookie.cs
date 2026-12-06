using Microsoft.AspNetCore.Identity;

namespace Tenure.Api.Common.Auth;

/// <summary>The cookie of 04-security.md SEC-08.</summary>
public static class SessionCookie
{
    public static readonly string Scheme = IdentityConstants.ApplicationScheme;

    public const string SecureName = "__Host-tenure_session";
    public const string PlainName = "tenure_session";

    /// <summary>8 hours, sliding (SEC-08).</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    /// <summary>A demo ticket lives until 24 hours after the organization's expiry (SEC-42).</summary>
    public static readonly TimeSpan DemoGrace = TimeSpan.FromHours(24);
}

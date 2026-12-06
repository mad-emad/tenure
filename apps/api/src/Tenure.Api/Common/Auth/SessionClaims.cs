using System.Security.Claims;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// The only values the session cookie carries: the user id, the organization id, the security
/// stamp, and for a demo session the demo marker (04-security.md SEC-09, SEC-42).
/// </summary>
internal static class SessionClaims
{
    public const string UserId = ClaimTypes.NameIdentifier;
    public const string OrganizationId = "tenure:org";
    public const string SecurityStamp = "tenure:stamp";
    public const string Demo = "tenure:demo";

    public static ClaimsPrincipal Create(
        Guid userId,
        Guid organizationId,
        string securityStamp,
        bool isDemo
    )
    {
        List<Claim> claims =
        [
            new(UserId, userId.ToString()),
            new(OrganizationId, organizationId.ToString()),
            new(SecurityStamp, securityStamp),
        ];
        if (isDemo)
        {
            claims.Add(new Claim(Demo, "1"));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, SessionCookie.Scheme));
    }

    public static (Guid UserId, Guid OrganizationId, string Stamp, bool IsDemo)? Read(
        ClaimsPrincipal principal
    )
    {
        if (
            Guid.TryParse(principal.FindFirstValue(UserId), out var user)
            && Guid.TryParse(principal.FindFirstValue(OrganizationId), out var organization)
            && principal.FindFirstValue(SecurityStamp) is { Length: > 0 } stamp
        )
        {
            return (
                user,
                organization,
                stamp,
                principal.HasClaim(c => string.Equals(c.Type, Demo, StringComparison.Ordinal))
            );
        }

        return null;
    }
}

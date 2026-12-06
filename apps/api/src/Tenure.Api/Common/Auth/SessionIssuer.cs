using Microsoft.AspNetCore.Authentication;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// Issues and ends the session cookie (04-security.md SEC-08, SEC-42). Used by sign-in, first-run
/// setup, the demo start and the demo person switch.
/// </summary>
public sealed class SessionIssuer(IHttpContextAccessor accessor)
{
    /// <summary>Signs the account in; a demo session ends 24 hours after its expiry and never slides.</summary>
    public Task SignInAsync(Account account, DateTimeOffset? demoExpiresAt)
    {
        var context = accessor.HttpContext
            ?? throw new InvalidOperationException("A session needs an HTTP request.");
        var principal = SessionClaims.Create(
            account.Id,
            account.OrganizationId,
            account.SecurityStamp ?? "",
            demoExpiresAt is not null
        );
        var properties = new AuthenticationProperties { IsPersistent = true };
        if (demoExpiresAt is { } expiry)
        {
            properties.ExpiresUtc = expiry + SessionCookie.DemoGrace;
            properties.AllowRefresh = false;
        }

        return context.SignInAsync(SessionCookie.Scheme, principal, properties);
    }

    /// <summary>Deletes the cookie of this browser.</summary>
    public Task SignOutAsync()
    {
        var context = accessor.HttpContext
            ?? throw new InvalidOperationException("A session needs an HTTP request.");
        return context.SignOutAsync(SessionCookie.Scheme);
    }
}

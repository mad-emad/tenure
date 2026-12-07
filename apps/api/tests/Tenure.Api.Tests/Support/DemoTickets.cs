using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Auth;

namespace Tenure.Api.Tests.Support;

/// <summary>
/// A session cookie with the demo marker, protected by the application's own cookie format, for
/// the cases of 04-security.md SEC-10 and SEC-42 that need an ended demo before the demo package
/// exists: a demo ticket whose organization no longer exists counts as an ended demo.
/// </summary>
public static class DemoTickets
{
    /// <summary>A <c>Cookie</c> header value for a demo ticket of an organization that does not exist.</summary>
    public static string EndedDemoCookie(ApiFactory api)
    {
        var options = api
            .Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(SessionCookie.Scheme);
        // The claim types of SessionClaims (SEC-09), with the demo marker of SEC-42.
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                    new Claim("tenure:org", Guid.NewGuid().ToString()),
                    new Claim("tenure:stamp", Guid.NewGuid().ToString("N")),
                    new Claim("tenure:demo", "1"),
                ],
                SessionCookie.Scheme
            )
        );
        var now = api.Clock.GetUtcNow();
        var ticket = new AuthenticationTicket(
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                IssuedUtc = now,
                ExpiresUtc = now + SessionCookie.DemoGrace,
                AllowRefresh = false,
            },
            SessionCookie.Scheme
        );
        return $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";
    }
}

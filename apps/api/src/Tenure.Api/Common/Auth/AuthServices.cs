using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Auth;

public static class AuthServices
{
    public const string ApplicationName = "Tenure";

    /// <summary>The cookie session, its validation and the policies (04-security.md §2.2, §4.2).</summary>
    public static IServiceCollection AddTenureAuth(this IServiceCollection services)
    {
        // The key ring lives in the database under a fixed application name (SEC-11).
        services
            .AddDataProtection()
            .SetApplicationName(ApplicationName)
            .PersistKeysToDbContext<AppDbContext>();

        services.AddAuthentication(SessionCookie.Scheme).AddCookie(SessionCookie.Scheme);
        services
            .AddOptions<CookieAuthenticationOptions>(SessionCookie.Scheme)
            .Configure<IOptions<TenureOptions>>(
                (options, tenure) =>
                {
                    // Secure flag and prefix follow the configured public URL, never the request (SEC-08, SEC-62).
                    var https =
                        Uri.TryCreate(tenure.Value.PublicUrl, UriKind.Absolute, out var uri)
                        && string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal);
                    options.Cookie.Name = https
                        ? SessionCookie.SecureName
                        : SessionCookie.PlainName;
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = https
                        ? CookieSecurePolicy.Always
                        : CookieSecurePolicy.None;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.Path = "/";
                    options.Cookie.Domain = null;
                    options.ExpireTimeSpan = SessionCookie.Lifetime;
                    options.SlidingExpiration = true;
                    options.Events.OnValidatePrincipal = SessionValidation.ValidateAsync;
                    // An API answers 401 and 403; it never redirects (AUTHZ-04).
                    options.Events.OnRedirectToLogin = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    };
                    options.Events.OnRedirectToAccessDenied = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    };
                }
            );

        Policies.Register(services.AddAuthorizationBuilder());
        services.AddSingleton<
            IAuthorizationMiddlewareResultHandler,
            ProblemAuthorizationResultHandler
        >();
        services.AddSingleton<IAuthorizationHandler, DirectReportsRequirement>();
        return services;
    }
}

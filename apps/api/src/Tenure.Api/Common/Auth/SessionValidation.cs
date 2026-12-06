using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// Validates every session against the database (04-security.md SEC-10), through the cookie
/// handler's principal-validation event. The load runs in a scope of its own that enters the
/// cookie's organization, so a refused cookie leaves the request's tenant context empty; on
/// success the request's context is entered and <see cref="CurrentUser"/> is filled.
/// </summary>
internal static class SessionValidation
{
    /// <summary>Set when the session was refused because its demo organization has ended.</summary>
    public const string DemoExpiredItem = "tenure:demo-expired";

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var http = context.HttpContext;
        var handling = http.GetEndpoint()?.Metadata.GetMetadata<SessionMetadata>()?.Handling;
        if (handling == SessionHandling.Ignore)
        {
            // Handled as anonymous; the cookie is left as it is (SEC-10).
            context.RejectPrincipal();
            return;
        }

        if (context.Principal is null || SessionClaims.Read(context.Principal) is not { } claims)
        {
            await RejectAsync(context, demoExpired: false, handling);
            return;
        }

        var services = http.RequestServices;
        var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
        var loaded = await LoadAsync(
            services,
            claims.UserId,
            claims.OrganizationId,
            http.RequestAborted
        );

        if (loaded is null)
        {
            // A demo ticket whose organization no longer exists has ended too (SEC-42).
            await RejectAsync(context, demoExpired: claims.IsDemo, handling);
            return;
        }

        if (loaded.IsDemo && loaded.DemoExpiresAt <= now)
        {
            await RejectAsync(context, demoExpired: true, handling);
            return;
        }

        var today = OrgClock.LocalDate(now, loaded.TimeZone);
        var maySignIn =
            loaded.ActivatedAt is not null
            && loaded.AccessSuspendedAt is null
            && (loaded.EndDate is null || loaded.EndDate >= today);
        if (
            !string.Equals(loaded.SecurityStamp, claims.Stamp, StringComparison.Ordinal)
            || !maySignIn
        )
        {
            await RejectAsync(context, demoExpired: false, handling);
            return;
        }

        // The organization is fixed for the rest of the request (ISO-05).
        services.GetRequiredService<TenantContext>().Enter(claims.OrganizationId);
        services.GetRequiredService<CurrentUser>().SignIn(loaded.ToFacts(claims.UserId));
    }

    private static async Task<Loaded?> LoadAsync(
        IServiceProvider services,
        Guid userId,
        Guid organizationId,
        CancellationToken ct
    )
    {
        await using var scope = services
            .GetRequiredService<IServiceScopeFactory>()
            .CreateAsyncScope();
        // The cookie is encrypted and signed by the server, so its organization is trustworthy;
        // the query below then runs through the ordinary tenant filter (SEC-10).
        using var entered = scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organizationId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await (
            from account in db.Set<Account>()
            join employee in db.Set<Employee>() on account.Id equals employee.Id
            join organization in db.Set<Organization>()
                on account.OrganizationId equals organization.Id
            where account.Id == userId
            select new Loaded(
                account.SecurityStamp,
                account.Kind,
                account.HasCompensationPermission,
                account.ActivatedAt,
                account.AccessSuspendedAt,
                account.Email,
                employee.Name,
                employee.EndDate,
                organization.TimeZone,
                organization.IsDemo,
                organization.DemoExpiresAt
            )
        )
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);
    }

    private static async Task RejectAsync(
        CookieValidatePrincipalContext context,
        bool demoExpired,
        SessionHandling? handling
    )
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(SessionCookie.Scheme);
        // On the instance, demo and sign-out endpoints an ended demo is simply no session.
        if (demoExpired && handling != SessionHandling.ToleratesEndedDemo)
        {
            context.HttpContext.Items[DemoExpiredItem] = true;
        }
    }

    private sealed record Loaded(
        string? SecurityStamp,
        AccountKind Kind,
        bool HasCompensationPermission,
        DateTimeOffset? ActivatedAt,
        DateTimeOffset? AccessSuspendedAt,
        string? Email,
        string Name,
        DateOnly? EndDate,
        string TimeZone,
        bool IsDemo,
        DateTimeOffset? DemoExpiresAt
    )
    {
        public SessionFacts ToFacts(Guid userId) =>
            new(
                userId,
                Name,
                Email ?? "",
                Kind == AccountKind.Admin,
                HasCompensationPermission,
                TimeZone,
                IsDemo,
                IsDemo ? DemoExpiresAt : null
            );
    }
}

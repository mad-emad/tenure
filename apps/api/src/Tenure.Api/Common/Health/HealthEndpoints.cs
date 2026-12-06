using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Health;

/// <summary>Liveness and readiness (05-architecture.md API-50, 08-self-hosting.md HOST-80 to HOST-82).</summary>
public static class HealthEndpoints
{
    private const string ReadyTag = "ready";

    public static IServiceCollection AddHealth(this IServiceCollection services)
    {
        services
            .AddHealthChecks()
            .AddDbContextCheck<AppDbContext>(
                name: "database",
                tags: [ReadyTag],
                customTestQuery: (db, ct) => db.Database.CanConnectAsync(ct)
            );
        services.Configure<HealthCheckServiceOptions>(options =>
        {
            foreach (var registration in options.Registrations)
            {
                registration.Timeout = TimeSpan.FromSeconds(2);
            }
        });
        return services;
    }

    public static IEndpointRouteBuilder MapHealth(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous()
            .ExcludeFromDescription();
        app.MapHealthChecks(
                "/health/ready",
                new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) }
            )
            .AllowAnonymous()
            .ExcludeFromDescription();
        return app;
    }
}

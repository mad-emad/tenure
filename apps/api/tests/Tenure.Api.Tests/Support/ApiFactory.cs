using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Email;
using Tenure.Api.Common.Hosting;

namespace Tenure.Api.Tests.Support;

/// <summary>
/// The in-memory API of the integration tests (07-testing.md section 3): the real application on
/// the test database, with one fixed clock, the two fakes, password hashing at one iteration and
/// no hosted service started (TEST-02, TEST-16, TEST-17, TEST-19). A platform test may map
/// endpoints of its own on top of the application's (<paramref name="endpoints"/>).
/// </summary>
public sealed class ApiFactory(
    string connectionString,
    FakeTimeProvider? clock = null,
    Action<IServiceCollection>? configure = null,
    IReadOnlyDictionary<string, string>? settings = null,
    bool runStartupChecks = false,
    Action<IEndpointRouteBuilder>? endpoints = null
) : WebApplicationFactory<Program>
{
    public const string SetupCode = "TEST-SETUP-CODE-0001";
    public const string ClientIpHeader = "X-Test-Client-Ip";
    public static readonly Uri PublicUrl = new("http://localhost");

    public FakeTimeProvider Clock { get; } = clock ?? TestClock.Create();

    public FakeMailDelivery Mail { get; } = new();

    public InMemoryFiles Files { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Tenure", connectionString);
        builder.UseSetting("Tenure:PublicUrl", PublicUrl.ToString().TrimEnd('/'));
        builder.UseSetting("Tenure:Storage:Path", Path.Combine(Path.GetTempPath(), "tenure-tests"));
        builder.UseSetting("Tenure:Setup:Code", SetupCode);
        builder.UseSetting("Tenure:Http:ClientIpHeader", ClientIpHeader);
        builder.UseSetting("Tenure:Email:Host", "smtp.example.test");
        builder.UseSetting("Tenure:Email:From", "Tenure <noreply@example.test>");
        builder.UseSetting("Tenure:Demo:Enabled", "false");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        foreach (
            var (key, value) in settings ?? new Dictionary<string, string>(StringComparer.Ordinal)
        )
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services =>
        {
            RemoveTenureHostedServices(services, runStartupChecks);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            services.RemoveAll<IMailDelivery>();
            services.AddSingleton<IMailDelivery>(Mail);
            services.AddSingleton(Mail);
            services.AddSingleton(Files);
            services.RemoveAll<IFileStore>();
            services.AddScoped<IFileStore, InMemoryFileStore>();
            services.Configure<PasswordHasherOptions>(options => options.IterationCount = 1);
            services.AddSingleton<IStartupFilter, LoopbackPeer>();
            if (endpoints is not null)
            {
                services.AddSingleton<IStartupFilter>(new TestEndpoints(endpoints));
            }

            configure?.Invoke(services);
        });
    }

    // TEST-19: the work of a hosted service is a public method the tests call. The daily-task host
    // stays registered as a singleton so tests can run it once. StartupTests keeps the start-up
    // checks, which only read.
    private static void RemoveTenureHostedServices(
        IServiceCollection services,
        bool keepStartupChecks
    )
    {
        var hosted = services
            .Where(d =>
                d.ServiceType == typeof(IHostedService)
                && (
                    d.ImplementationType?.Assembly == typeof(Program).Assembly
                    || d.ImplementationFactory is not null
                )
                && !(keepStartupChecks && d.ImplementationType == typeof(StartupChecks))
            )
            .ToList();
        foreach (var descriptor in hosted)
        {
            services.Remove(descriptor);
        }
    }

    // The test server has no peer address; the client-address header is honoured only from a
    // private or loopback peer (04-security.md SEC-61), so each test client gets its own address.
    private sealed class LoopbackPeer : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.Use(
                    (context, nextMiddleware) =>
                    {
                        context.Connection.RemoteIpAddress ??= IPAddress.Loopback;
                        return nextMiddleware(context);
                    }
                );
                next(app);
            };
    }

    // Program has mapped every endpoint before the host starts, and the route table is read on
    // the first request, so endpoints added here join the same routing as the application's.
    private sealed class TestEndpoints(Action<IEndpointRouteBuilder> map) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                next(app);
                map(app.Properties.Values.OfType<IEndpointRouteBuilder>().First());
            };
    }
}

/// <summary>The fixed instant of 07-testing.md TEST-17: Wednesday 2027-03-10 10:00 UTC.</summary>
public static class TestClock
{
    public static readonly DateTimeOffset Start = new(2027, 3, 10, 10, 0, 0, TimeSpan.Zero);

    public static FakeTimeProvider Create() => new(Start);
}

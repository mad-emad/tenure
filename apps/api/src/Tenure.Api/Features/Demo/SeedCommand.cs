using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Hosting;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// <c>seed [--time-zone &lt;IANA zone&gt;]</c> (05-architecture.md API-02, 06-tooling.md
/// <c>pnpm db:seed</c>): provisions one demo organization with the whole story in the development
/// database, through the same organization factory as "Try demo", and prints how to enter it.
/// Refused with exit code 2 unless <c>ASPNETCORE_ENVIRONMENT=Development</c>.
/// </summary>
public sealed class SeedCommand : IConsoleCommand
{
    public const int Refused = 2;

    public string Name => "seed";

    public async Task<int> RunAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken
    )
    {
        string? timeZone = null;
        if (
            arguments.Count == 2
            && string.Equals(arguments[0], "--time-zone", StringComparison.Ordinal)
        )
        {
            timeZone = arguments[1];
        }
        else if (arguments.Count != 0)
        {
            ConsoleOutput.Error("Usage: seed [--time-zone <IANA zone>]");
            return Refused;
        }

        await using var host = CommandHost.Create();
        if (!host.GetRequiredService<CommandEnvironment>().IsDevelopment)
        {
            ConsoleOutput.Error("seed runs only with ASPNETCORE_ENVIRONMENT=Development.");
            return Refused;
        }

        try
        {
            await using var scope = host.CreateAsyncScope();
            await SeedAsync(scope.ServiceProvider, timeZone, cancellationToken);
            return 0;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            ConsoleOutput.Error($"Seeding failed: {exception.GetType().Name}: {exception.Message}");
            return 1;
        }
    }

    /// <summary>The command's work (the tests call it with the test host's services).</summary>
    public static async Task<Guid> SeedAsync(
        IServiceProvider services,
        string? timeZone,
        CancellationToken ct
    )
    {
        var zone = ZoneOrLocal(timeZone);
        var key = Guid.NewGuid();
        var endsAt = services
            .GetRequiredService<TimeProvider>()
            .GetUtcNow()
            .AddHours(services.GetRequiredService<IOptions<DemoOptions>>().Value.LifetimeHours);
        var created = await services
            .GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                OrganizationProfile.Demo,
                new NewOrganization
                {
                    Name = DemoStory.OrganizationName,
                    TimeZone = zone,
                    Currency = DemoStory.Currency,
                    DemoEndsAt = endsAt,
                    DemoStartKey = key.ToString("D"),
                },
                ct
            );

        ConsoleOutput.Line(
            $"Seeded the demo organization \"{DemoStory.OrganizationName}\" in {zone}; it ends at {endsAt:u}."
        );
        ConsoleOutput.Line("To enter it:");
        ConsoleOutput.Line(
            "  1. Start the app with the demo on: Tenure__Demo__Enabled=true pnpm dev"
        );
        ConsoleOutput.Line(
            "  2. Open http://localhost:3000/demo and run this in the browser console:"
        );
        ConsoleOutput.Line(
            $"     await fetch(\"/api/v1/demo\", {{ method: \"POST\", headers: {{ \"Content-Type\": \"application/json\", \"Idempotency-Key\": \"{key:D}\" }}, body: \"{{}}\" }}); location.reload();"
        );
        ConsoleOutput.Line(
            "  3. Choose Lina Haddad (HR Admin), Mateo Fernández (team lead) or Amara Okafor (contributor)."
        );
        ConsoleOutput.Line("     The demo bar switches between them.");
        return created.OrganizationId;
    }

    // The developer's own zone, so the story's "today" is theirs; UTC when it has no IANA name.
    private static string ZoneOrLocal(string? requested)
    {
        if (requested is { Length: > 0 })
        {
            return OrgClock.IsKnownZone(requested) ? requested : "UTC";
        }

        var local = TimeZoneInfo.Local;
        if (local.HasIanaId)
        {
            return local.Id;
        }

        return
            TimeZoneInfo.TryConvertWindowsIdToIanaId(local.Id, out var iana)
            && OrgClock.IsKnownZone(iana)
            ? iana
            : "UTC";
    }
}

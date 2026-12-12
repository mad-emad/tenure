using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Demo;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>The <c>seed</c> console command (05-architecture.md API-02, 06-tooling.md).</summary>
[Trait("Kind", "Integration")]
public sealed class SeedCommandTests(DemoApi demo) : IClassFixture<DemoApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "API-02")]
    public async Task Seed_provisions_the_demo_story_and_says_how_to_enter_it()
    {
        var (organizationId, printed) = await ConsoleCapture.RunAsync(async () =>
        {
            await using var scope = demo.Api.Services.CreateAsyncScope();
            return await SeedCommand.SeedAsync(scope.ServiceProvider, "Asia/Dubai", Ct);
        });

        await using var check = demo.Api.Services.CreateAsyncScope();
        using var entered = check
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organizationId);
        var db = check.ServiceProvider.GetRequiredService<AppDbContext>();
        var organization = await db.CurrentOrganization.AsNoTracking().SingleAsync(Ct);
        Assert.True(organization.IsDemo);
        Assert.Equal("Asia/Dubai", organization.TimeZone);
        Assert.Equal(56, await db.Set<Employee>().CountAsync(Ct));
        Assert.Contains(organization.DemoStartKey!, printed, StringComparison.Ordinal);
        Assert.Contains("Tenure__Demo__Enabled=true", printed, StringComparison.Ordinal);
        Assert.Contains("Mateo Fernández", printed, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "API-02")]
    public async Task Seed_is_refused_outside_development()
    {
        // The test process does not run as Development.
        var (exit, _) = await ConsoleCapture.RunAsync(() => new SeedCommand().RunAsync([], Ct));

        Assert.Equal(SeedCommand.Refused, exit);
    }

    [Fact]
    [Trait("Req", "API-02")]
    public async Task Seed_refuses_unknown_arguments()
    {
        var (exit, _) = await ConsoleCapture.RunAsync(() =>
            new SeedCommand().RunAsync(["--everything"], Ct)
        );

        Assert.Equal(SeedCommand.Refused, exit);
    }
}

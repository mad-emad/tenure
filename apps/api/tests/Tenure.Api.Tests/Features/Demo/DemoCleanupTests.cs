using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Features.Demo;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>The cleanup of ended demo organizations (09-demo.md DEMO-62, DEMO-63; 07-testing.md TEST-19).</summary>
[Trait("Kind", "Integration")]
public sealed class DemoCleanupTests(DemoApi demo) : IClassFixture<DemoApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DEMO-62")]
    [Trait("Req", "DEMO-63")]
    public async Task The_cleanup_deletes_only_ended_demo_organizations()
    {
        var real = await TestOrganization.CreateAsync(demo.Api, Ct);
        var now = demo.Clock.GetUtcNow();
        var ending = await demo.CreateDemoAsync(now.AddHours(1));
        var endingLater = await demo.CreateDemoAsync(now.AddHours(2));
        var live = await demo.CreateDemoAsync(now.AddHours(5));
        demo.Clock.Advance(TimeSpan.FromHours(3));
        var cleanup = demo.Api.Services.GetRequiredService<DemoCleanup>();

        var deleted = await cleanup.RunOnceAsync(Ct);

        Assert.Equal(2, deleted);
        var left = (await demo.DemoOrganizationsAsync()).Select(o => o.Id).ToList();
        Assert.DoesNotContain(ending, left);
        Assert.DoesNotContain(endingLater, left);
        Assert.Contains(live, left);
        // The real organization is untouched: its Admin still signs in.
        await AuthedClient.ForAsync(real.Admin, Ct);

        Assert.Equal(0, await cleanup.RunOnceAsync(Ct));
    }
}

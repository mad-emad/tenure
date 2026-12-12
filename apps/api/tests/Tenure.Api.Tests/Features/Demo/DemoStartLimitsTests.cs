using System.Net;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>The cap on live demo organizations (09-demo.md DEMO-51).</summary>
[Trait("Kind", "Integration")]
public sealed class DemoCapacityTests(OneDemoApi demo) : IClassFixture<OneDemoApi>
{
    [Fact]
    [Trait("Req", "DEMO-51")]
    public async Task A_start_at_the_cap_waits_for_the_earliest_expiry()
    {
        await demo.StartAsync();

        using var refused = await DemoApi.PostStartAsync(demo.Browser());

        await Problems.AssertAsync(
            refused,
            HttpStatusCode.ServiceUnavailable,
            "demo.capacity_reached"
        );
        // The only live organization ends in 4 hours; the wait is never under 60 seconds.
        Assert.Equal(TimeSpan.FromHours(4), refused.Headers.RetryAfter!.Delta);

        demo.Clock.Advance(TimeSpan.FromHours(4));
        using var allowed = await DemoApi.PostStartAsync(demo.Browser());
        Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
    }
}

/// <summary>The provisioning slots (09-demo.md DEMO-52).</summary>
[Trait("Kind", "Integration")]
public sealed class DemoBusyTests(OneSlotDemoApi demo) : IClassFixture<OneSlotDemoApi>
{
    [Fact]
    [Trait("Req", "DEMO-52")]
    public async Task A_start_that_finds_no_slot_in_15_seconds_is_told_to_retry()
    {
        var ct = TestContext.Current.CancellationToken;
        var first = DemoApi.PostStartAsync(demo.Browser());
        await demo.Gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(60), ct);

        var second = DemoApi.PostStartAsync(demo.Browser());
        // The wait runs on the application's clock: move it until the second start gives up.
        for (var i = 0; i < 400 && !second.IsCompleted; i++)
        {
            demo.Clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(25, ct);
        }

        using var refused = await second;
        await Problems.AssertAsync(refused, HttpStatusCode.ServiceUnavailable, "demo.busy");
        Assert.Equal(TimeSpan.FromSeconds(15), refused.Headers.RetryAfter!.Delta);

        demo.Gate.Open.TrySetResult();
        using var created = await first;
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }
}

/// <summary>Provisioning is one transaction (09-demo.md DEMO-02).</summary>
[Trait("Kind", "Integration")]
public sealed class DemoProvisioningTransactionTests(FailingDemoApi demo)
    : IClassFixture<FailingDemoApi>
{
    [Fact]
    [Trait("Req", "DEMO-02")]
    [Trait("Req", "DEMO-50")]
    public async Task A_failed_story_leaves_no_organization_and_no_used_start()
    {
        var browser = demo.Browser();
        // More failures than the address's starts an hour: a failed start is not counted.
        for (var i = 0; i < 4; i++)
        {
            using var failed = await DemoApi.PostStartAsync(browser);
            await Problems.AssertAsync(
                failed,
                HttpStatusCode.InternalServerError,
                "common.internal_error"
            );
        }

        Assert.Empty(await demo.DemoOrganizationsAsync());
    }
}

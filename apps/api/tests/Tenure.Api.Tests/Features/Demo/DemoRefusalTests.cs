using Tenure.Api.Features.Demo;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>The waits of the demo limits' refusals (09-demo.md DEMO-50 to DEMO-52).</summary>
[Trait("Kind", "Unit")]
public sealed class DemoRefusalTests
{
    [Theory]
    [Trait("Req", "DEMO-50")]
    [InlineData(1, "You can start another in 1 minute.")]
    [InlineData(60, "You can start another in 1 minute.")]
    [InlineData(61, "You can start another in 2 minutes.")]
    [InlineData(1380, "You can start another in 23 minutes.")]
    public void The_address_wait_is_whole_minutes_rounded_up(int seconds, string expected) =>
        Assert.Equal(expected, DemoRefusal.AddressWait(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [Trait("Req", "DEMO-52")]
    [InlineData(0.2, 1)]
    [InlineData(15, 15)]
    [InlineData(15.1, 16)]
    public void Retry_after_is_whole_seconds_rounded_up(double seconds, int expected) =>
        Assert.Equal(expected, DemoRefusal.Seconds(TimeSpan.FromSeconds(seconds)));
}

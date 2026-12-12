using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>A demo API whose cap is one live demo organization (DEMO-51).</summary>
public sealed class OneDemoApi : DemoApi
{
    protected override IReadOnlyDictionary<string, string> Settings { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Tenure:Demo:MaxLiveOrganizations"] = "1",
        };
}

/// <summary>A demo API with one provisioning slot and a seed that waits for the test (DEMO-52).</summary>
public sealed class OneSlotDemoApi : DemoApi
{
    public BlockingSeed.Gate Gate { get; } = new();

    protected override IReadOnlyDictionary<string, string> Settings { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Tenure:Demo:ConcurrentProvisionings"] = "1",
        };

    protected override void Configure(IServiceCollection services)
    {
        services.AddSingleton(Gate);
        services.AddScoped<IDemoSeed, BlockingSeed>();
    }
}

/// <summary>A demo API whose story fails after every module has seeded (DEMO-02).</summary>
public sealed class FailingDemoApi : DemoApi
{
    protected override void Configure(IServiceCollection services) =>
        services.AddScoped<IDemoSeed, FailingSeed>();
}

/// <summary>A demo API with three demo writes a minute (DEMO-53).</summary>
public sealed class SlowWritesDemoApi : DemoApi
{
    public const int PerMinute = 3;

    protected override IReadOnlyDictionary<string, string> Settings { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Tenure:Demo:WritesPerMinute"] = PerMinute.ToString(
                System.Globalization.CultureInfo.InvariantCulture
            ),
        };
}

/// <summary>Runs after every module's seed and waits until the test opens the gate.</summary>
public sealed class BlockingSeed(BlockingSeed.Gate gate) : IDemoSeed
{
    public int Order => 10_000;

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        gate.Entered.TrySetResult();
        await gate.Open.Task.WaitAsync(ct);
    }

    public sealed class Gate
    {
        public TaskCompletionSource Entered { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Open { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}

/// <summary>Fails after every module's seed, so the whole story must roll back.</summary>
public sealed class FailingSeed : IDemoSeed
{
    public int Order => 10_000;

    public Task SeedAsync(DemoSeedContext context, CancellationToken ct) =>
        throw new InvalidOperationException("The test seed fails on purpose.");
}

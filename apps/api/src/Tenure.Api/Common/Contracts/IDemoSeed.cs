namespace Tenure.Api.Common.Contracts;

/// <summary>A module's part of the demo story (05-architecture.md API-41, 09-demo.md).</summary>
public interface IDemoSeed
{
    public int Order { get; }

    public Task SeedAsync(DemoSeedContext context, CancellationToken ct);
}

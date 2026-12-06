namespace Tenure.Api.Common.Hosting;

/// <summary>A command run instead of the web server, found by its name (05-architecture.md API-02).</summary>
public interface IConsoleCommand
{
    public string Name { get; }

    public Task<int> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken);
}

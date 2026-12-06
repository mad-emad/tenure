using System.Threading.Channels;

namespace Tenure.Api.Common.Email;

/// <summary>
/// The in-process email queue of 04-security.md SEC-23. A work item runs later in a scope of
/// its own, so a response never waits on a lookup or on mail. Consumed by
/// <see cref="EmailOutboxService"/>; the test host drains it with <see cref="RunPendingAsync"/>.
/// </summary>
public sealed partial class EmailOutbox(IServiceScopeFactory scopes, ILogger<EmailOutbox> logger)
{
    private readonly Channel<Func<IServiceProvider, CancellationToken, Task>> items =
        Channel.CreateUnbounded<Func<IServiceProvider, CancellationToken, Task>>(
            new UnboundedChannelOptions { SingleReader = true }
        );

    public void Enqueue(Func<IServiceProvider, CancellationToken, Task> work) =>
        items.Writer.TryWrite(work);

    /// <summary>Runs every item queued so far.</summary>
    public async Task RunPendingAsync(CancellationToken ct)
    {
        while (items.Reader.TryRead(out var work))
        {
            await RunAsync(work, ct);
        }
    }

    internal async Task RunUntilStoppedAsync(CancellationToken ct)
    {
        await foreach (var work in items.Reader.ReadAllAsync(ct))
        {
            await RunAsync(work, ct);
        }
    }

    private async Task RunAsync(
        Func<IServiceProvider, CancellationToken, Task> work,
        CancellationToken ct
    )
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await work(scope.ServiceProvider, ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailed(logger, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "A queued email task failed")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}

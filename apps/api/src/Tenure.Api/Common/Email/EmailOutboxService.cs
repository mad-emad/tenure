namespace Tenure.Api.Common.Email;

/// <summary>The hosted service that consumes <see cref="EmailOutbox"/> (05-architecture.md API-38).</summary>
public sealed class EmailOutboxService(EmailOutbox queue) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        queue.RunUntilStoppedAsync(stoppingToken);
}

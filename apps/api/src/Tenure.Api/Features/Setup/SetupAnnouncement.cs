using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Setup;

/// <summary>
/// At start, issues and logs the generated setup code while setup is open (08-self-hosting.md
/// HOST-52), or warns that a configured code is still set after setup is complete (HOST-54).
/// </summary>
public sealed partial class SetupAnnouncement(
    IServiceScopeFactory scopes,
    SetupCode code,
    IOptions<DemoOptions> demo,
    ILogger<SetupAnnouncement> logger
) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var complete = await SetupAvailability.AnyRealOrganizationAsync(db, cancellationToken);
        if (!complete && !demo.Value.Enabled)
        {
            code.EnsureIssued();
        }
        else if (complete && code.IsConfigured)
        {
            LogCodeStillSet(logger);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Tenure__Setup__Code is set but setup is complete; remove it from the environment"
    )]
    private static partial void LogCodeStillSet(ILogger logger);
}

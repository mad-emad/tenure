using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Hosting;

/// <summary>
/// The start-up checks of 08-self-hosting.md: time-zone data and ICU (HOST-12), the storage folder
/// (HOST-65) and a schema with no pending migration (HOST-43). A failure is logged and stops the
/// process before it listens.
/// </summary>
public sealed partial class StartupChecks(
    IServiceScopeFactory scopes,
    IOptions<StorageOptions> storage,
    IOptions<TenureOptions> tenure,
    ILogger<StartupChecks> logger
) : IHostedService
{
    private static readonly string[] Zones =
    [
        "America/New_York",
        "Asia/Kolkata",
        "Pacific/Auckland",
    ];

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        CheckTimeZones();
        CheckStorage();
        await CheckSchemaAsync(cancellationToken);

        var url = tenure.Value.PublicUri;
        if (
            string.Equals(url.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
            && !url.IsLoopback
        )
        {
            LogPlainHttp(logger);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void CheckTimeZones()
    {
        try
        {
            foreach (var zone in Zones)
            {
                TimeZoneInfo.FindSystemTimeZoneById(zone);
            }

            _ = CultureInfo.GetCultureInfo("en-US", predefinedOnly: true);
        }
        catch (Exception exception)
            when (exception
                    is TimeZoneNotFoundException
                        or InvalidTimeZoneException
                        or CultureNotFoundException
            )
        {
            LogMissingZoneData(logger, exception.Message);
            throw new InvalidOperationException("Time-zone data or ICU is missing.", exception);
        }
    }

    private void CheckStorage()
    {
        var path = storage.Value.Path;
        try
        {
            var probe = Path.Combine(path, $".probe-{Guid.NewGuid():N}");
            File.WriteAllBytes(probe, []);
            File.Delete(probe);
        }
        catch (Exception exception)
            when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            LogStorageNotWritable(logger, path);
            throw new InvalidOperationException(
                "Tenure:Storage:Path is not a writable folder.",
                exception
            );
        }
    }

    private async Task CheckSchemaAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
        {
            LogSchemaBehind(logger);
            throw new InvalidOperationException("The database schema has pending migrations.");
        }
    }

    [LoggerMessage(
        Level = LogLevel.Critical,
        Message = "Time-zone data or ICU is missing: {Reason}"
    )]
    private static partial void LogMissingZoneData(ILogger logger, string reason);

    [LoggerMessage(
        Level = LogLevel.Critical,
        Message = "Tenure:Storage:Path {Path} does not exist or is not writable"
    )]
    private static partial void LogStorageNotWritable(ILogger logger, string path);

    [LoggerMessage(
        Level = LogLevel.Critical,
        Message = "Database schema is behind this version of Tenure; run the migrate service"
    )]
    private static partial void LogSchemaBehind(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Tenure:PublicUrl uses plain http on an address other than localhost; sessions need https"
    )]
    private static partial void LogPlainHttp(ILogger logger);
}

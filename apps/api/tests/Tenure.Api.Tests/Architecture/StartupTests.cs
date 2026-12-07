using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Hosting;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The API's start (04-security.md SEC-70, SEC-72, 08-self-hosting.md CFG-01, CFG-03, HOST-12,
/// HOST-43, HOST-65): the checks come first, a missing secret stops it by name, nothing secret
/// is logged, and an empty optional variable keeps its default.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class StartupTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "HOST-43")]
    [Trait("Req", "HOST-65")]
    public void The_start_up_checks_start_before_every_other_hosted_service()
    {
        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions { EnvironmentName = "Testing" }
        );

        builder.AddPlatformServices();

        var hosted = builder.Services.Where(d => d.ServiceType == typeof(IHostedService)).ToList();
        Assert.True(hosted.Count > 1);
        Assert.Equal(typeof(StartupChecks), hosted[0].ImplementationType);
    }

    [Fact]
    [Trait("Req", "SEC-70")]
    public async Task A_missing_connection_string_stops_the_start_naming_the_key()
    {
        await using var api = new ApiFactory("");

        var failure = Record.Exception(() => api.Server);

        Assert.NotNull(failure);
        Assert.Contains(
            "ConnectionStrings:Tenure is required",
            Describe(failure),
            StringComparison.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "SEC-72")]
    public async Task The_start_logs_neither_the_database_nor_the_smtp_password()
    {
        var connection = new NpgsqlConnectionStringBuilder(await TestDatabase.SharedAsync());
        // A trusted test server ignores a password it does not need; one that needs it has it.
        connection.Password ??= $"db-{Guid.NewGuid():N}";
        var smtpPassword = $"smtp-{Guid.NewGuid():N}";
        var storage = Directory.CreateTempSubdirectory("tenure-startup-").FullName;
        var logs = new CapturedLogs();
        try
        {
            await using var api = new ApiFactory(
                connection.ConnectionString,
                configure: services => services.AddSingleton<ILoggerProvider>(logs),
                settings: new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["Logging:LogLevel:Default"] = "Trace",
                    ["Tenure:Storage:Path"] = storage,
                    ["Tenure:Email:Username"] = "mailer",
                    ["Tenure:Email:Password"] = smtpPassword,
                },
                runStartupChecks: true
            );
            using var client = AuthedClient.Anonymous(api);
            using var signIn = await client.PostAsJsonAsync(
                "/api/v1/session",
                new { email = "nobody@example.test", password = "not the password" },
                Ct
            );

            Assert.NotEmpty(logs.Lines);
            Assert.DoesNotContain(logs.Lines, line =>
                line.Contains(connection.Password, StringComparison.Ordinal)
            );
            Assert.DoesNotContain(logs.Lines, line =>
                line.Contains(smtpPassword, StringComparison.Ordinal)
            );
            Assert.DoesNotContain(logs.Lines, line =>
                line.Contains("not the password", StringComparison.Ordinal)
            );
        }
        finally
        {
            Directory.Delete(storage, recursive: true);
        }
    }

    [Fact]
    [Trait("Req", "CFG-03")]
    public void An_empty_optional_variable_keeps_the_options_default()
    {
        // A prefix of this test's own, because the environment is shared by the whole run.
        var prefix = $"TENURE_TEST_{Guid.NewGuid():N}_";
        var name = $"{prefix}Tenure__Email__Port";
        // Windows deletes a variable set to "", so a blank value stands for the empty one.
        Environment.SetEnvironmentVariable(name, " ");
        try
        {
            var configuration = new ConfigurationManager();
            configuration.AddEnvironmentVariables(prefix);

            NonEmptyEnvironmentVariables.ReplaceIn(configuration);

            Assert.Null(configuration["Tenure:Email:Port"]);
            var email = new EmailOptions();
            configuration.GetSection(EmailOptions.Section).Bind(email);
            Assert.Equal(587, email.Port);
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    private static string Describe(Exception exception) =>
        exception.InnerException is null
            ? exception.Message
            : $"{exception.Message} {Describe(exception.InnerException)}";

    // Every log line of the host, message and exception, at every level.
    private sealed class CapturedLogs : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _lines = new();

        public IReadOnlyCollection<string> Lines => _lines;

        public ILogger CreateLogger(string categoryName) => new Logger(_lines);

        public void Dispose() { }

        private sealed class Logger(ConcurrentQueue<string> lines) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                lines.Enqueue(state.ToString() ?? "");
                return null;
            }

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter
            ) => lines.Enqueue($"{formatter(state, exception)} {exception}");
        }
    }
}

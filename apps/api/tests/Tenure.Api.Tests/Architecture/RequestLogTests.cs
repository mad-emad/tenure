using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tenure.Api.Common.Hosting;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// One request line per request with the method, route template, status code and duration, and
/// nothing from the URL's values or query (08-self-hosting.md HOST-86). The assertions read the
/// line's structured values, not its text.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class RequestLogTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "HOST-86")]
    public async Task Each_request_logs_its_route_template_status_and_duration_only()
    {
        var lines = new RequestLines();
        await using var api = new ApiFactory(
            await TestDatabase.SharedAsync(),
            configure: services => services.AddSingleton<ILoggerProvider>(lines),
            settings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Logging:LogLevel:Default"] = "Information",
            }
        );
        using var client = AuthedClient.Anonymous(api);
        var id = Guid.NewGuid();

        using var instance = await client.GetAsync("/api/v1/instance?secret=hunter2", Ct);
        using var department = await client.GetAsync($"/api/v1/departments/{id}", Ct);
        var logged = await lines.TakeAsync(2);

        var byRoute = logged.ToDictionary(line => (string)line["Route"]!, StringComparer.Ordinal);
        Assert.Equal("GET", byRoute["/api/v1/instance"]["Method"]);
        Assert.Equal(200, byRoute["/api/v1/instance"]["StatusCode"]);
        Assert.Equal(401, byRoute["/api/v1/departments/{id:guid}"]["StatusCode"]);
        Assert.All(logged, line => Assert.IsType<long>(line["ElapsedMilliseconds"]));
        var values = logged.SelectMany(line => line.Values).Select(v => $"{v}").ToList();
        Assert.DoesNotContain(values, v => v.Contains("hunter2", StringComparison.Ordinal));
        Assert.DoesNotContain(values, v =>
            v.Contains(id.ToString(), StringComparison.OrdinalIgnoreCase)
        );
    }

    // The structured values of each request line.
    private sealed class RequestLines : ILoggerProvider
    {
        private readonly ConcurrentQueue<Dictionary<string, object?>> _lines = new();
        private readonly SemaphoreSlim _arrived = new(0);

        public async Task<IReadOnlyList<Dictionary<string, object?>>> TakeAsync(int count)
        {
            // A line is written after its response is sent, so it may trail the client.
            for (var i = 0; i < count; i++)
            {
                Assert.True(await _arrived.WaitAsync(TimeSpan.FromSeconds(10), Ct));
            }

            return [.. _lines];
        }

        public ILogger CreateLogger(string categoryName) =>
            string.Equals(categoryName, RequestLog.Category, StringComparison.Ordinal)
                ? new Logger(this)
                : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public void Dispose() => _arrived.Dispose();

        private sealed class Logger(RequestLines owner) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter
            )
            {
                if (state is IReadOnlyList<KeyValuePair<string, object?>> values)
                {
                    owner._lines.Enqueue(
                        values
                            .Where(pair =>
                                !string.Equals(
                                    pair.Key,
                                    "{OriginalFormat}",
                                    StringComparison.Ordinal
                                )
                            )
                            .ToDictionary(
                                pair => pair.Key,
                                pair => pair.Value,
                                StringComparer.Ordinal
                            )
                    );
                    owner._arrived.Release();
                }
            }
        }
    }
}

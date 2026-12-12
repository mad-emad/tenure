using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Demo;
using Tenure.Api.Tests.Support;
using OrganizationEntity = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>
/// An API with the demo enabled on a database of its own, so the cap, the cleanup and the counts
/// of live demo organizations see only this class's rows (07-testing.md TEST-11). Tests in one
/// class run one after another, so a test may move the clock.
/// </summary>
public class DemoApi : IAsyncLifetime
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private IsolatedDatabase? _database;
    private ApiFactory? _api;

    public ApiFactory Api => _api ?? throw new InvalidOperationException("Not started.");

    public FakeTimeProvider Clock => Api.Clock;

    /// <summary>Settings beyond <c>Tenure:Demo:Enabled</c>; a derived fixture changes a limit.</summary>
    protected virtual IReadOnlyDictionary<string, string> Settings { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal);

    protected virtual void Configure(IServiceCollection services) { }

    public async ValueTask InitializeAsync()
    {
        _database = await TestDatabase.CreateIsolatedAsync(TestContext.Current.CancellationToken);
        var settings = new Dictionary<string, string>(Settings, StringComparer.Ordinal)
        {
            ["Tenure:Demo:Enabled"] = "true",
        };
        _api = new ApiFactory(_database.ConnectionString, settings: settings, configure: Configure);
        _ = _api.Server;
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }

    /// <summary>A browser with no session and an address of its own.</summary>
    public HttpClient Browser() => AuthedClient.Anonymous(Api);

    /// <summary>Sends a start (or a start-over) with the key, or a fresh one.</summary>
    public static async Task<HttpResponseMessage> PostStartAsync(
        HttpClient client,
        Guid? key = null,
        string? timeZone = "Europe/Berlin",
        string path = "/api/v1/demo"
    )
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(new { timeZone }),
        };
        request.Headers.Add(StartDemo.IdempotencyHeader, (key ?? Guid.NewGuid()).ToString());
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>Starts a demo in a new browser, which is then signed in as its HR Admin.</summary>
    public async Task<(HttpClient Browser, DemoStartResponse Started)> StartAsync()
    {
        var browser = Browser();
        using var response = await PostStartAsync(browser);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var started = await response.Content.ReadFromJsonAsync<DemoStartResponse>(
            Json,
            TestContext.Current.CancellationToken
        );
        return (browser, started!);
    }

    /// <summary>The demo organizations of this database, as the cleanup and the cap see them.</summary>
    public async Task<IReadOnlyList<OrganizationEntity>> DemoOrganizationsAsync()
    {
        await using var scope = Api.Services.CreateAsyncScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Set<OrganizationEntity>()
            .AsNoTracking()
            .Where(o => o.IsDemo)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>A demo organization made directly through the factory, for a fixed key or expiry.</summary>
    public async Task<Guid> CreateDemoAsync(DateTimeOffset endsAt, Guid? key = null)
    {
        await using var scope = Api.Services.CreateAsyncScope();
        var created = await scope
            .ServiceProvider.GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                OrganizationProfile.Demo,
                new NewOrganization
                {
                    Name = DemoStory.OrganizationName,
                    TimeZone = "UTC",
                    Currency = DemoStory.Currency,
                    DemoEndsAt = endsAt,
                    DemoStartKey = key?.ToString("D"),
                },
                TestContext.Current.CancellationToken
            );
        return created.OrganizationId;
    }
}

[assembly: AssemblyFixture(typeof(Tenure.Api.Tests.Support.TestHost))]

namespace Tenure.Api.Tests.Support;

/// <summary>
/// The run's shared API on the shared test database (07-testing.md TEST-13). Both are made on the
/// first request for them, so a run of unit or structural tests never waits for a database.
/// </summary>
public sealed class TestHost : IAsyncDisposable
{
    private readonly Lazy<Task<ApiFactory>> _api = new(async () =>
    {
        var factory = new ApiFactory(await TestDatabase.SharedAsync());
        _ = factory.Server; // starts the host once, before tests run in parallel
        return factory;
    });

    public Task<ApiFactory> ApiAsync() => _api.Value;

    public async ValueTask DisposeAsync()
    {
        if (_api.IsValueCreated)
        {
            await (await _api.Value).DisposeAsync();
        }
    }
}

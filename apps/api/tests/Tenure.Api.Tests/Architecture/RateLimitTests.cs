using System.Net;
using System.Text;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The anonymous routes' limits per client address (04-security.md SEC-29, SEC-30). Each test
/// client has an address of its own, so a case spends only its own budget.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class RateLimitTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string, int> Budgets =>
        new()
        {
            { "/api/v1/session", 10 },
            { "/api/v1/password-resets", 5 },
            // Reset completion, invitation preview and acceptance share one budget (SEC-30).
            {
                "/api/v1/password-resets/complete /api/v1/invitations/preview /api/v1/invitations/accept",
                10
            },
            { "/api/v1/setup/code-check /api/v1/setup", 10 },
        };

    [Theory]
    [Trait("Req", "SEC-30")]
    [MemberData(nameof(Budgets))]
    public async Task A_route_refuses_one_request_past_its_limit_per_address(
        string routes,
        int limit
    )
    {
        var api = await host.ApiAsync();
        using var client = AuthedClient.Anonymous(api);
        using var other = AuthedClient.Anonymous(api);
        var paths = routes.Split(' ');

        for (var i = 0; i < limit; i++)
        {
            using var allowed = await PostAsync(client, paths[i % paths.Length]);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        using var refused = await PostAsync(client, paths[0]);
        Assert.True(refused.Headers.RetryAfter?.Delta > TimeSpan.Zero);
        await Problems.AssertAsync(refused, HttpStatusCode.TooManyRequests, "common.rate_limited");

        // Another address has its own budget (SEC-29).
        using var elsewhere = await PostAsync(other, paths[0]);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, elsewhere.StatusCode);
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path) =>
        client.PostAsync(
            path,
            new StringContent(
                """{"email":"nobody@example.com","password":"wrong","token":"x","code":"x"}""",
                Encoding.UTF8,
                "application/json"
            ),
            Ct
        );
}

using System.Net;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Setup;

/// <summary><c>GET /api/v1/instance</c> on the shared host (04-security.md SEC-10, SEC-34).</summary>
[Trait("Kind", "Integration")]
public sealed class InstanceTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "SEC-10")]
    public async Task An_ended_demo_cookie_is_treated_as_absent_and_cleared()
    {
        var api = await host.ApiAsync();
        using var client = AuthedClient.Anonymous(api);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/instance");
        request.Headers.Add("Cookie", DemoTickets.EndedDemoCookie(api));

        using var response = await client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cleared = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("tenure_session=;", cleared, StringComparison.Ordinal);
        Assert.Contains("expires=Thu, 01 Jan 1970", cleared, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Req", "SEC-42")]
    public async Task An_ended_demo_cookie_elsewhere_answers_demo_expired()
    {
        var api = await host.ApiAsync();
        using var client = AuthedClient.Anonymous(api);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session");
        request.Headers.Add("Cookie", DemoTickets.EndedDemoCookie(api));

        using var response = await client.SendAsync(request, Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Unauthorized, "demo.expired");
    }
}

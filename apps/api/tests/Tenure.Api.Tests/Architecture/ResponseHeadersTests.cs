using System.Net;
using Tenure.Api.Common.Hosting;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The API's side of the response headers (04-security.md SEC-63) and of "no CORS" (SEC-60). The
/// web container's page headers and file responses (SEC-52) are tested where they are set.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class ResponseHeadersTests(TestHost host)
{
    private const string ForeignOrigin = "https://attacker.example.com";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [Trait("Req", "SEC-63")]
    [InlineData("/api/v1/instance")]
    [InlineData("/api/v1/session")]
    [InlineData("/api/v1/no-such-route")]
    public async Task Every_api_response_carries_the_security_headers(string path)
    {
        using var client = AuthedClient.Anonymous(await host.ApiAsync());

        using var response = await client.GetAsync(path, Ct);

        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("same-origin", Header(response, "Referrer-Policy"));
        Assert.Equal("DENY", Header(response, "X-Frame-Options"));
        Assert.Equal(SecurityHeaders.ApiPolicy, Header(response, "Content-Security-Policy"));
        Assert.Contains("no-store", Header(response, "Cache-Control"), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "SEC-60")]
    public async Task No_cors_header_is_ever_sent()
    {
        using var client = AuthedClient.Anonymous(await host.ApiAsync());
        client.DefaultRequestHeaders.Remove("Origin");
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/v1/session");
        preflight.Headers.Add("Origin", ForeignOrigin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        using var read = new HttpRequestMessage(HttpMethod.Get, "/api/v1/instance");
        read.Headers.Add("Origin", ForeignOrigin);

        using var preflightResponse = await client.SendAsync(preflight, Ct);
        using var readResponse = await client.SendAsync(read, Ct);

        Assert.Equal(HttpStatusCode.OK, readResponse.StatusCode);
        Assert.DoesNotContain(Names(preflightResponse).Concat(Names(readResponse)), name =>
            name.StartsWith("Access-Control-", StringComparison.OrdinalIgnoreCase)
        );
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values)
        || response.Content.Headers.TryGetValues(name, out values)
            ? string.Join(", ", values)
            : "";

    private static IEnumerable<string> Names(HttpResponseMessage response) =>
        response.Headers.Select(h => h.Key).Concat(response.Content.Headers.Select(h => h.Key));
}

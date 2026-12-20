using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Tenure.Api.Common.Auth;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Every state-changing <c>/api</c> endpoint, anonymous ones included, refuses a request that is
/// not same-origin with <c>403 common.cross_site_request</c> (04-security.md SEC-27).
/// </summary>
[Trait("Kind", "Integration")]
public sealed partial class CrossSiteRequestTests(TestHost host)
{
    private const string ForeignOrigin = "https://attacker.example.com";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string, string> NotSameOrigin =>
        new()
        {
            { "Sec-Fetch-Site", "cross-site" },
            { "Sec-Fetch-Site", "same-site" },
            { "Origin", ForeignOrigin },
        };

    [Theory]
    [Trait("Req", "SEC-27")]
    [MemberData(nameof(NotSameOrigin))]
    public async Task Every_unsafe_endpoint_refuses_a_request_that_is_not_same_origin(
        string header,
        string value
    )
    {
        var api = await host.ApiAsync();
        var unsafeEndpoints = EndpointCatalog
            .All.Where(e =>
                e.Route.StartsWith("/api/", StringComparison.Ordinal)
                && SameOrigin.IsUnsafe(e.Method)
            )
            .ToList();
        Assert.NotEmpty(unsafeEndpoints);

        var wrong = new List<string>();
        foreach (var endpoint in unsafeEndpoints)
        {
            using var client = AuthedClient.Anonymous(api);
            client.DefaultRequestHeaders.Remove("Origin");
            using var request = new HttpRequestMessage(
                new HttpMethod(endpoint.Method),
                Concrete(endpoint.Route)
            )
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            };
            request.Headers.Add(header, value);

            using var response = await client.SendAsync(request, Ct);

            var code = await CodeOf(response);
            if (
                response.StatusCode != HttpStatusCode.Forbidden
                || !string.Equals(code, "common.cross_site_request", StringComparison.Ordinal)
            )
            {
                wrong.Add($"{endpoint}: {(int)response.StatusCode} {code}");
            }
        }

        Assert.Empty(wrong);
    }

    [Fact]
    [Trait("Req", "SEC-27")]
    public async Task A_same_origin_request_and_a_cross_site_read_pass()
    {
        var api = await host.ApiAsync();
        using var client = AuthedClient.Anonymous(api);

        using var signIn = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        signIn.Headers.Add("Sec-Fetch-Site", "same-origin");
        using var sameOrigin = await client.SendAsync(signIn, Ct);

        using var read = new HttpRequestMessage(HttpMethod.Get, "/api/v1/instance");
        read.Headers.Add("Sec-Fetch-Site", "cross-site");
        using var crossSiteRead = await client.SendAsync(read, Ct);

        Assert.NotEqual(
            "common.cross_site_request",
            await CodeOf(sameOrigin),
            StringComparer.Ordinal
        );
        Assert.Equal(HttpStatusCode.OK, crossSiteRead.StatusCode);
    }

    [Fact]
    [Trait("Req", "SEC-27")]
    public async Task The_check_holds_whatever_the_letter_case_of_the_path()
    {
        var api = await host.ApiAsync();
        using var client = AuthedClient.Anonymous(api);
        client.DefaultRequestHeaders.Remove("Origin");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/API/v1/session")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Sec-Fetch-Site", "cross-site");

        using var response = await client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("common.cross_site_request", await CodeOf(response));
    }

    private static string Concrete(string route) =>
        RouteParameter().Replace(route, _ => Guid.NewGuid().ToString());

    private static async Task<string> CodeOf(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync(Ct);
        if (body.Length == 0 || body[0] != '{')
        {
            return "";
        }

        using var json = JsonDocument.Parse(body);
        return json.RootElement.TryGetProperty("code", out var code) ? code.GetString() ?? "" : "";
    }

    [GeneratedRegex(@"\{[^}]+\}", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex RouteParameter();
}

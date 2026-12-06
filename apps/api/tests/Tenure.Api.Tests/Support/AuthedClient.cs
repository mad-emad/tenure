using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Tenure.Api.Tests.Support;

/// <summary>
/// HTTP clients for the tests (07-testing.md TEST-16): the real cookie sign-in, the Origin header
/// the same-origin check expects, and a client address of its own so rate limits never couple
/// tests that run in parallel.
/// </summary>
public static class AuthedClient
{
    private static int _addresses;

    /// <summary>A client signed in as the person, keeping the session cookie.</summary>
    public static async Task<HttpClient> ForAsync(TestPerson person, CancellationToken ct)
    {
        var client = Anonymous(person.Organization.Api);
        using var response = await client.PostAsJsonAsync(
            "/api/v1/session",
            new Credentials(person.Email, person.Password),
            ct
        );
        if (response.StatusCode != HttpStatusCode.NoContent)
        {
            throw new InvalidOperationException(
                $"Sign-in as {person.Name} answered {(int)response.StatusCode}: "
                    + await response.Content.ReadAsStringAsync(ct)
            );
        }

        return client;
    }

    /// <summary>A client with no session.</summary>
    public static HttpClient Anonymous(ApiFactory api)
    {
        var client = api.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = ApiFactory.PublicUrl,
                AllowAutoRedirect = false,
                HandleCookies = true,
            }
        );
        client.DefaultRequestHeaders.Add(
            "Origin",
            ApiFactory.PublicUrl.GetLeftPart(UriPartial.Authority)
        );
        client.DefaultRequestHeaders.Add(ApiFactory.ClientIpHeader, NextAddress().ToString());
        return client;
    }

    private sealed record Credentials(string Email, string Secret)
    {
        [System.Text.Json.Serialization.JsonPropertyName("password")]
        public string Secret { get; } = Secret;
    }

    private static IPAddress NextAddress()
    {
        var n = Interlocked.Increment(ref _addresses);
        return new IPAddress([10, (byte)(n >> 16), (byte)(n >> 8), (byte)n]);
    }
}

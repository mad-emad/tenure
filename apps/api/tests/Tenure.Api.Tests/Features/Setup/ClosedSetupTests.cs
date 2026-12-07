using System.Net;
using System.Text;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Setup;

/// <summary>
/// Once a non-demo organization exists, setup's endpoints answer 404 to every request, whatever
/// its body (04-security.md SEC-31), on the shared host.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class ClosedSetupTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [Trait("Req", "SEC-31")]
    [InlineData("/api/v1/setup", "{}")]
    [InlineData("/api/v1/setup", "{")]
    [InlineData("/api/v1/setup", "{\"code\":\"\",\"organizationName\":\"\"}")]
    [InlineData("/api/v1/setup/code-check", "{}")]
    [InlineData("/api/v1/setup/code-check", "{\"code\":\"\"}")]
    [InlineData("/api/v1/setup/code-check", "{\"code\":\"TEST-SETUP-CODE-0001\"}")]
    public async Task Closed_setup_answers_404_whatever_the_body(string route, string body)
    {
        // A non-demo organization closes setup (SEC-31).
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var client = AuthedClient.Anonymous(organization.Api);

        using var response = await client.PostAsync(
            route,
            new StringContent(body, Encoding.UTF8, "application/json"),
            Ct
        );

        await Problems.AssertAsync(response, HttpStatusCode.NotFound, "common.not_found");
    }
}

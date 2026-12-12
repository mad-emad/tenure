using System.Net;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>Without <c>Tenure:Demo:Enabled</c> the demo endpoints do not exist (09-demo.md DEMO-04).</summary>
[Trait("Kind", "Integration")]
public sealed class DemoDisabledTests(TestHost host)
{
    [Theory]
    [Trait("Req", "DEMO-04")]
    [InlineData("GET", "/api/v1/demo")]
    [InlineData("POST", "/api/v1/demo")]
    [InlineData("POST", "/api/v1/demo/start-over")]
    public async Task The_demo_endpoints_answer_not_found(string method, string path)
    {
        var client = AuthedClient.Anonymous(await host.ApiAsync());
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (string.Equals(method, "POST", StringComparison.Ordinal))
        {
            request.Content = JsonContent.Create(new { });
            request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await Problems.AssertAsync(response, HttpStatusCode.NotFound, "common.not_found");
    }
}

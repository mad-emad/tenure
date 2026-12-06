using System.Net;
using System.Text.Json;

namespace Tenure.Api.Tests.Support;

/// <summary>Assertions on the ProblemDetails body of 05-architecture.md §3.5.</summary>
public static class Problems
{
    public static async Task<JsonElement> AssertAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code
    )
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(
            response.StatusCode == status,
            $"Expected {(int)status} {code}, got {(int)response.StatusCode}: {body}"
        );
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = JsonElement.Parse(body);
        Assert.Equal(code, problem.GetProperty("code").GetString());
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        return problem;
    }
}

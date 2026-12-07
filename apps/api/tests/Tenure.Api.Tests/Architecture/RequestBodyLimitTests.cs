using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The request-body limits of 04-security.md SEC-44: 1 MB everywhere, 5 MB plus 64 KB on an
/// upload endpoint, 2 MB on the employee import, and <c>413 common.payload_too_large</c> above.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class RequestBodyLimitTests(TestHost host)
{
    private const int OverOneMegabyte = (1024 * 1024) + 1;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "SEC-44")]
    public async Task A_body_over_one_megabyte_is_refused_on_a_signed_in_endpoint()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var client = await AuthedClient.ForAsync(organization.Admin, Ct);

        using var response = await client.PostAsync(
            "/api/v1/departments",
            JsonOfLength(OverOneMegabyte),
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.RequestEntityTooLarge,
            "common.payload_too_large"
        );
    }

    [Fact]
    [Trait("Req", "SEC-44")]
    public async Task A_body_over_one_megabyte_is_refused_on_an_anonymous_endpoint()
    {
        using var client = AuthedClient.Anonymous(await host.ApiAsync());

        using var response = await client.PostAsync(
            "/api/v1/session",
            JsonOfLength(OverOneMegabyte),
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.RequestEntityTooLarge,
            "common.payload_too_large"
        );
    }

    [Fact]
    [Trait("Req", "SEC-44")]
    public async Task A_body_of_one_megabyte_reaches_the_endpoint()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var client = await AuthedClient.ForAsync(organization.Admin, Ct);

        using var response = await client.PostAsync(
            "/api/v1/departments",
            JsonOfLength(1024 * 1024),
            Ct
        );

        // The name is far over its length limit: the endpoint read the body and refused its shape.
        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Fact]
    [Trait("Req", "SEC-44")]
    public void Upload_and_import_endpoints_raise_the_limit_and_others_keep_one_megabyte()
    {
        Assert.Equal(1024 * 1024, RequestBodyLimits.For(Build(_ => { })));
        Assert.Equal(
            (5 * 1024 * 1024) + (64 * 1024),
            RequestBodyLimits.For(Build(b => b.AcceptsUpload()))
        );
        Assert.Equal(2 * 1024 * 1024, RequestBodyLimits.For(Build(b => b.AcceptsEmployeeImport())));
        Assert.Equal(1024 * 1024, RequestBodyLimits.For(null));
    }

    // A JSON object of exactly `length` bytes: one long department name.
    private static StringContent JsonOfLength(int length)
    {
        const string start = "{\"name\":\"";
        const string end = "\"}";
        var json = start + new string('a', length - start.Length - end.Length) + end;
        return new StringContent(json, Encoding.UTF8, "application/json");
    }

    private static Endpoint Build(Action<Conventions> mark)
    {
        var conventions = new Conventions();
        mark(conventions);
        var builder = new RouteEndpointBuilder(
            _ => Task.CompletedTask,
            RoutePatternFactory.Parse("/probe"),
            order: 0
        );
        conventions.ApplyTo(builder);
        return builder.Build();
    }

    private sealed class Conventions : IEndpointConventionBuilder
    {
        private readonly List<Action<EndpointBuilder>> _conventions = [];

        public void Add(Action<EndpointBuilder> convention) => _conventions.Add(convention);

        public void ApplyTo(EndpointBuilder builder)
        {
            foreach (var convention in _conventions)
            {
                convention(builder);
            }
        }
    }
}

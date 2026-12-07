using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The framework's own 415 and 405 endpoints answer their status with the problem body of
/// 05-architecture.md §3.5, while an endpoint that declares no policy stays refused by the
/// deny-all fallback (04-security.md AUTHZ-01). The platform has no upload endpoint of its own,
/// so these tests map two on a separate API.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class FrameworkRejectionTests(FrameworkRejectionTests.ProbeApi probe)
    : IClassFixture<FrameworkRejectionTests.ProbeApi>
{
    private const string Upload = "/api/v1/probe/upload";
    private const string Undeclared = "/api/v1/probe/undeclared";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "API-17")]
    [Trait("Req", "API-60")]
    public async Task A_json_body_to_an_upload_endpoint_answers_415_for_an_allowed_caller()
    {
        var organization = await TestOrganization.CreateAsync(probe.Api, Ct);
        using var client = await AuthedClient.ForAsync(organization.Admin, Ct);

        using var response = await client.PutAsync(Upload, Json(), Ct);

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnsupportedMediaType,
            "common.unsupported_media_type"
        );
    }

    [Fact]
    [Trait("Req", "API-60")]
    public async Task A_json_body_to_an_upload_endpoint_answers_415_to_every_caller()
    {
        var organization = await TestOrganization.CreateAsync(probe.Api, Ct);
        var employee = await organization.AddPersonAsync(Ct, "Sam Staff");
        using var signedIn = await AuthedClient.ForAsync(employee, Ct);
        using var anonymous = AuthedClient.Anonymous(probe.Api);

        using var refused = await signedIn.PutAsync(Upload, Json(), Ct);
        using var unsigned = await anonymous.PutAsync(Upload, Json(), Ct);

        // The framework's endpoint does nothing but answer its status; no handler runs.
        await Problems.AssertAsync(
            refused,
            HttpStatusCode.UnsupportedMediaType,
            "common.unsupported_media_type"
        );
        await Problems.AssertAsync(
            unsigned,
            HttpStatusCode.UnsupportedMediaType,
            "common.unsupported_media_type"
        );
    }

    [Fact]
    [Trait("Req", "AUTHZ-18")]
    public async Task A_multipart_body_reaches_the_upload_handler_through_its_policy()
    {
        var organization = await TestOrganization.CreateAsync(probe.Api, Ct);
        var employee = await organization.AddPersonAsync(Ct, "Sam Staff");
        using var admin = await AuthedClient.ForAsync(organization.Admin, Ct);
        using var staff = await AuthedClient.ForAsync(employee, Ct);
        using var anonymous = AuthedClient.Anonymous(probe.Api);

        using var allowed = await admin.PutAsync(Upload, Multipart(), Ct);
        using var forbidden = await staff.PutAsync(Upload, Multipart(), Ct);
        using var unauthenticated = await anonymous.PutAsync(Upload, Multipart(), Ct);

        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        await Problems.AssertAsync(forbidden, HttpStatusCode.Forbidden, "common.forbidden");
        await Problems.AssertAsync(
            unauthenticated,
            HttpStatusCode.Unauthorized,
            "common.unauthenticated"
        );
    }

    [Fact]
    [Trait("Req", "AUTHZ-01")]
    public async Task An_endpoint_with_no_policy_is_still_refused()
    {
        var organization = await TestOrganization.CreateAsync(probe.Api, Ct);
        using var admin = await AuthedClient.ForAsync(organization.Admin, Ct);
        using var anonymous = AuthedClient.Anonymous(probe.Api);

        using var forbidden = await admin.PutAsync(Undeclared, Json(), Ct);
        using var unauthenticated = await anonymous.PutAsync(Undeclared, Json(), Ct);

        await Problems.AssertAsync(forbidden, HttpStatusCode.Forbidden, "common.forbidden");
        await Problems.AssertAsync(
            unauthenticated,
            HttpStatusCode.Unauthorized,
            "common.unauthenticated"
        );
        Assert.Equal(0, probe.UndeclaredCalls);
    }

    [Fact]
    [Trait("Req", "API-17")]
    public async Task A_method_the_route_does_not_have_answers_405()
    {
        var organization = await TestOrganization.CreateAsync(probe.Api, Ct);
        using var client = await AuthedClient.ForAsync(organization.Admin, Ct);

        using var response = await client.DeleteAsync(Upload, Ct);

        // §3.5 has no code for 405; the platform's status mapping gives it common.not_found.
        await Problems.AssertAsync(response, HttpStatusCode.MethodNotAllowed, "common.not_found");
        Assert.Contains("PUT", response.Content.Headers.Allow, StringComparer.Ordinal);
    }

    [Fact]
    [Trait("Req", "AUTHZ-01")]
    public void Only_a_framework_endpoint_without_access_metadata_is_exempt()
    {
        var framework = new Endpoint(
            _ => Task.CompletedTask,
            EndpointMetadataCollection.Empty,
            "415 HTTP Unsupported Media Type"
        );
        var namedLikeIt = new RouteEndpointBuilder(
            _ => Task.CompletedTask,
            RoutePatternFactory.Parse("/api/v1/probe"),
            order: 0
        )
        {
            DisplayName = "415 HTTP Unsupported Media Type",
        }.Build();
        var declaring = new Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(new AuthorizeAttribute(Policies.Admin)),
            "405 HTTP Method Not Supported"
        );
        var other = new Endpoint(
            _ => Task.CompletedTask,
            EndpointMetadataCollection.Empty,
            "404 HTTP Not Found"
        );

        Assert.True(FrameworkRejections.Is(framework));
        Assert.False(FrameworkRejections.Is(namedLikeIt));
        Assert.False(FrameworkRejections.Is(declaring));
        Assert.False(FrameworkRejections.Is(other));
        Assert.False(FrameworkRejections.Is(null));
    }

    private static StringContent Json() => new("{}", Encoding.UTF8, "application/json");

    private static MultipartFormDataContent Multipart()
    {
        var file = new ByteArrayContent([1, 2, 3]);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return new MultipartFormDataContent { { file, "file", "probe.bin" } };
    }

    /// <summary>The real API with a test-only upload endpoint and an endpoint with no policy.</summary>
    public sealed class ProbeApi : IAsyncLifetime
    {
        private int _undeclaredCalls;

        public ApiFactory Api { get; private set; } = null!;

        public int UndeclaredCalls => Volatile.Read(ref _undeclaredCalls);

        public async ValueTask InitializeAsync() =>
            Api = new ApiFactory(await TestDatabase.SharedAsync(), endpoints: Map);

        public ValueTask DisposeAsync() => Api.DisposeAsync();

        private void Map(IEndpointRouteBuilder app)
        {
            app.MapPut(Upload, ([FromForm] IFormFile file) => TypedResults.NoContent())
                .AcceptsUpload()
                .DisableAntiforgery()
                .RequireAuthorization(Policies.Admin);
            app.MapPut(Undeclared, () =>
            {
                Interlocked.Increment(ref _undeclaredCalls);
                return TypedResults.NoContent();
            });
        }
    }
}

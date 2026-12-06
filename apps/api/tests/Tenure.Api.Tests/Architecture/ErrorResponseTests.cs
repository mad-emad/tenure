using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Every kind of failure becomes the ProblemDetails of 05-architecture.md §3.5 with its catalogue
/// code. Real exceptions (a real unique violation from PostgreSQL, a real unresolved body id) go
/// through the registered exception handler, because no endpoint of the platform raises all of
/// them yet.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class ErrorResponseTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "API-16")]
    public async Task Domain_exception_answers_its_code_and_status()
    {
        var (status, problem) = await HandleAsync(new DomainException(IdentityErrors.LinkInvalid));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("identity.link_invalid", problem.GetProperty("code").GetString());
        Assert.Equal(IdentityErrors.LinkInvalid.Title, problem.GetProperty("title").GetString());
        Assert.Equal("about:blank", problem.GetProperty("type").GetString());
        Assert.True(problem.TryGetProperty("traceId", out _));
    }

    [Fact]
    [Trait("Req", "API-19")]
    public async Task Validation_failure_answers_400_with_field_errors()
    {
        using var client = AuthedClient.Anonymous(await host.ApiAsync());

        using var response = await client.PostAsJsonAsync(
            "/api/v1/session",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["email"] = "",
                ["password"] = "",
            },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("email", out _));
    }

    [Fact]
    [Trait("Req", "ISO-13")]
    public async Task Unknown_body_id_answers_422_invalid_reference_naming_the_field()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var failure = await Assert.ThrowsAsync<DomainException>(() =>
            organization.ReadAsync(db =>
                db.RequireReferenceAsync<Company>(Guid.NewGuid(), "companyId", Ct)
            )
        );

        var (status, problem) = await HandleAsync(failure);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Equal("common.invalid_reference", problem.GetProperty("code").GetString());
        Assert.True(problem.GetProperty("errors").TryGetProperty("companyId", out _));
    }

    [Fact]
    [Trait("Req", "API-18")]
    public async Task Unique_violation_answers_409_conflict_with_the_field()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var failure = await Assert.ThrowsAsync<DbUpdateException>(() =>
            organization.WriteAsync(
                (_, db) =>
                {
                    db.AddRange(
                        new Company("Twin", "Twin One Ltd"),
                        new Company("Twin", "Twin Two Ltd")
                    );
                    return Task.CompletedTask;
                },
                Ct
            )
        );

        var (status, problem) = await HandleAsync(failure);

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("common.conflict", problem.GetProperty("code").GetString());
        Assert.Equal("name", problem.GetProperty("field").GetString());
    }

    [Fact]
    [Trait("Req", "API-30")]
    public async Task Concurrent_decision_answers_409_state_changed()
    {
        var (status, problem) = await HandleAsync(
            new DbUpdateConcurrencyException("Another person decided first.")
        );

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("common.state_changed", problem.GetProperty("code").GetString());
    }

    [Fact]
    [Trait("Req", "API-17")]
    public async Task Unhandled_exception_answers_500_with_only_the_trace_id()
    {
        var (status, problem) = await HandleAsync(
            new InvalidOperationException("Internal detail that must not leak.")
        );

        Assert.Equal(HttpStatusCode.InternalServerError, status);
        Assert.Equal("common.internal_error", problem.GetProperty("code").GetString());
        Assert.DoesNotContain("must not leak", problem.GetRawText(), StringComparison.Ordinal);
        Assert.False(
            problem.TryGetProperty("detail", out var detail)
                && detail.ValueKind == JsonValueKind.String
        );
        Assert.True(problem.TryGetProperty("traceId", out _));
    }

    [Fact]
    [Trait("Req", "API-17")]
    public async Task Unknown_route_answers_404_not_found()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var client = await AuthedClient.ForAsync(organization.Admin, Ct);

        using var response = await client.GetAsync($"/api/v1/files/{Guid.NewGuid()}", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.NotFound, "common.not_found");
    }

    private async Task<(HttpStatusCode Status, JsonElement Problem)> HandleAsync(
        Exception exception
    )
    {
        var api = await host.ApiAsync();
        await using var scope = api.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Response.Body = new MemoryStream();
        var handler = scope
            .ServiceProvider.GetServices<IExceptionHandler>()
            .OfType<ProblemExceptionHandler>()
            .Single();

        Assert.True(await handler.TryHandleAsync(context, exception, Ct));

        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        return (
            (HttpStatusCode)context.Response.StatusCode,
            JsonElement.Parse(await reader.ReadToEndAsync(Ct))
        );
    }
}

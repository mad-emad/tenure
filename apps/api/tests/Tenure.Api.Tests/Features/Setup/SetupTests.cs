using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.Setup;
using Tenure.Api.Tests.Support;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Tests.Features.Setup;

/// <summary>
/// First-run setup on a fresh database of its own (04-security.md SEC-31 to SEC-34,
/// 08-self-hosting.md HOST-50 to HOST-58, 07-testing.md TEST-11), each on a fresh database
/// per test (xUnit makes one class instance per test), so tests never see each other's setup.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class SetupTests : IAsyncLifetime
{
    private IsolatedDatabase _database = null!;
    private ApiFactory _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = await TestDatabase.CreateIsolatedAsync(Ct);
        _api = new ApiFactory(_database.ConnectionString);
    }

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();
        await _database.DisposeAsync();
    }

    [Fact]
    [Trait("Req", "SEC-33")]
    [Trait("Req", "X-80")]
    public async Task Setup_creates_the_organization_and_its_admin_once_then_disappears()
    {
        using var client = AuthedClient.Anonymous(_api);
        Assert.True((await InstanceAsync(client)).GetProperty("setupRequired").GetBoolean());
        // Every account belongs to an organization (cascade), so no organization means no user.
        Assert.Equal(0, await CountOrganizationsAsync());

        using var wrongCode = await client.PostAsJsonAsync(
            "/api/v1/setup/code-check",
            new { code = "WRONG-CODE-0000-0000" },
            Ct
        );
        using var rightCode = await client.PostAsJsonAsync(
            "/api/v1/setup/code-check",
            new
            {
                code = ApiFactory
                    .SetupCode.ToLowerInvariant()
                    .Replace("-", "", StringComparison.Ordinal),
            },
            Ct
        );
        using var wrongSubmit = await client.PostAsJsonAsync(
            "/api/v1/setup",
            Body(code: "WRONG-CODE-0000-0000"),
            Ct
        );
        using var created = await client.PostAsJsonAsync("/api/v1/setup", UncleanBody(), Ct);
        var session = await client.GetFromJsonAsync<JsonElement>("/api/v1/session", Ct);

        await Problems.AssertAsync(wrongCode, HttpStatusCode.Forbidden, "setup.invalid_code");
        Assert.Equal(HttpStatusCode.NoContent, rightCode.StatusCode);
        await Problems.AssertAsync(wrongSubmit, HttpStatusCode.Forbidden, "setup.invalid_code");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var capabilities = session.GetProperty("capabilities");
        Assert.True(capabilities.GetProperty("isAdmin").GetBoolean());
        Assert.True(capabilities.GetProperty("hasCompensationPermission").GetBoolean());
        Assert.Equal(
            "Acme Works",
            session.GetProperty("organization").GetProperty("name").GetString()
        );
        await AssertWhatSetupCreatedAsync();

        Assert.False((await InstanceAsync(client)).GetProperty("setupRequired").GetBoolean());
        using var checkAfter = await client.PostAsJsonAsync(
            "/api/v1/setup/code-check",
            new { code = ApiFactory.SetupCode },
            Ct
        );
        using var submitAfter = await client.PostAsJsonAsync(
            "/api/v1/setup",
            Body(email: "second@example.test"),
            Ct
        );
        await Problems.AssertAsync(checkAfter, HttpStatusCode.NotFound, "common.not_found");
        await Problems.AssertAsync(submitAfter, HttpStatusCode.NotFound, "common.not_found");
        Assert.Equal(1, await CountOrganizationsAsync());
    }

    [Fact]
    [Trait("Req", "HOST-58")]
    [Trait("Req", "API-20")]
    public async Task Invalid_fields_answer_400_with_camel_case_keys_and_create_nothing()
    {
        using var client = AuthedClient.Anonymous(_api);
        var body = Body(email: "admin@example.test");
        body["organizationName"] = " A ";
        body["timeZone"] = "Mars/Olympus_Mons";
        body["currency"] = "JPY";
        body["confirmPassword"] = "something else entirely";

        using var response = await client.PostAsJsonAsync("/api/v1/setup", body, Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        var keys = problem
            .GetProperty("errors")
            .EnumerateObject()
            .Select(p => p.Name)
            .Order(StringComparer.Ordinal);
        Assert.Equal(
            ["confirmPassword", "currency", "organizationName", "timeZone"],
            keys,
            StringComparer.Ordinal
        );
        Assert.Equal(0, await CountOrganizationsAsync());
    }

    [Fact]
    [Trait("Req", "HOST-58")]
    public async Task Names_over_the_setup_form_limits_answer_400_and_create_nothing()
    {
        using var client = AuthedClient.Anonymous(_api);
        var body = Body();
        body["organizationName"] = new string('a', 101);
        body["companyLegalName"] = new string('b', 151);
        body["adminName"] = new string('c', 101);

        using var response = await client.PostAsJsonAsync("/api/v1/setup", body, Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        var keys = problem
            .GetProperty("errors")
            .EnumerateObject()
            .Select(p => p.Name)
            .Order(StringComparer.Ordinal);
        Assert.Equal(
            ["adminName", "companyLegalName", "organizationName"],
            keys,
            StringComparer.Ordinal
        );
        Assert.Equal(0, await CountOrganizationsAsync());
    }

    [Fact]
    [Trait("Req", "HOST-55")]
    public async Task Two_concurrent_submissions_create_one_organization()
    {
        using var first = AuthedClient.Anonymous(_api);
        using var second = AuthedClient.Anonymous(_api);

        var responses = await Task.WhenAll(
            first.PostAsJsonAsync("/api/v1/setup", Body(email: "first@example.test"), Ct),
            second.PostAsJsonAsync("/api/v1/setup", Body(email: "second@example.test"), Ct)
        );

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.NotFound],
            responses.Select(r => r.StatusCode).Order()
        );
        Assert.Equal(1, await CountOrganizationsAsync());
        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    [Fact]
    [Trait("Req", "SEC-31")]
    public async Task Setup_stays_closed_while_the_demo_is_enabled()
    {
        await using var demo = new ApiFactory(
            _database.ConnectionString,
            settings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Tenure:Demo:Enabled"] = "true",
            }
        );
        using var client = AuthedClient.Anonymous(demo);

        var instance = await InstanceAsync(client);
        using var check = await client.PostAsJsonAsync(
            "/api/v1/setup/code-check",
            new { code = ApiFactory.SetupCode },
            Ct
        );

        Assert.False(instance.GetProperty("setupRequired").GetBoolean());
        Assert.True(instance.GetProperty("demoEnabled").GetBoolean());
        Assert.Equal(4, instance.GetProperty("demoLifetimeHours").GetInt32());
        Assert.Equal(3, instance.EnumerateObject().Count());
        await Problems.AssertAsync(check, HttpStatusCode.NotFound, "common.not_found");
    }

    private async Task AssertWhatSetupCreatedAsync()
    {
        await using var scope = _api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var organization = await db.Set<OrganizationRow>().SingleAsync(Ct);
        Assert.False(organization.IsDemo);
        Assert.Equal("Europe/Berlin", organization.TimeZone);
        Assert.Equal("EUR", organization.Currency);
        using var entered = scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organization.Id);
        var admin = await db.Set<Employee>().SingleAsync(Ct);
        Assert.Equal("Grace Admin", admin.Name);
        Assert.Equal("EMP-0001", admin.EmployeeNumber);
        var account = await db.Set<Account>().SingleAsync(Ct);
        Assert.Equal(AccountKind.Admin, account.Kind);
        Assert.Equal("grace@example.test", account.Email);
        Assert.NotNull(account.ActivatedAt);
        var audit = await db.Set<AuditEvent>().SingleAsync(Ct);
        Assert.Equal(OrganizationFactory.SetupNote, audit.Note);
        Assert.Null(audit.ActorId);
    }

    private async Task<int> CountOrganizationsAsync()
    {
        await using var scope = _api.Services.CreateAsyncScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Set<OrganizationRow>()
            .CountAsync(Ct);
    }

    private static async Task<JsonElement> InstanceAsync(HttpClient client) =>
        await client.GetFromJsonAsync<JsonElement>("/api/v1/instance", Ct);

    // The valid body with text that is cleaned before it is validated and stored (X-80).
    private static Dictionary<string, string> UncleanBody()
    {
        var body = Body();
        body["code"] = $" {ApiFactory.SetupCode}\r\n";
        body["organizationName"] = "\tAcme\u0000 Works ";
        body["adminName"] = " Grace Admin\u0007";
        body["adminEmail"] = "grace@example.test\r\n";
        return body;
    }

    private static Dictionary<string, string> Body(
        string code = ApiFactory.SetupCode,
        string email = "grace@example.test"
    ) =>
        new(StringComparer.Ordinal)
        {
            ["code"] = code,
            ["organizationName"] = "Acme Works",
            ["timeZone"] = "Europe/Berlin",
            ["currency"] = "EUR",
            ["companyLegalName"] = "Acme Works GmbH",
            ["adminName"] = "Grace Admin",
            ["adminEmail"] = email,
            ["password"] = TestOrganization.Password,
            ["confirmPassword"] = TestOrganization.Password,
        };
}

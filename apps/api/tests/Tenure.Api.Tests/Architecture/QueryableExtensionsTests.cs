using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Features.Organization;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The id, search, scope and paging helpers every module copies (05-architecture.md API-35,
/// API-57, 02-rules/cross-cutting.md X-20, 04-security.md AUTHZ-09).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class QueryableExtensionsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "API-35")]
    public async Task Per_request_values_reach_the_database_as_parameters()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = Guid.CreateVersion7();
        const string term = "zebra-crossing";

        await using var signedIn = await SignedInScope.EnterAsync(organization.Admin, admin: true);
        var db = signedIn.Db;
        var access = signedIn.Services.GetRequiredService<Access>();
        string[] queries =
        [
            db.Set<Department>().WhereSearch(term, d => d.Name).ToQueryString(),
            db.Set<Department>().Where(QueryableExtensions.ById<Department>(id)).ToQueryString(),
            db.Set<Department>().Where(QueryableExtensions.IdIn<Department>([id])).ToQueryString(),
            access.Scope(db.Set<Employee>(), ListScope.Me, e => e.Id).ToQueryString(),
        ];

        foreach (var sql in queries.Select(StatementOf))
        {
            Assert.DoesNotContain(term, sql, StringComparison.Ordinal);
            Assert.DoesNotContain(id.ToString(), sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(
                organization.Admin.Id.ToString(),
                sql,
                StringComparison.OrdinalIgnoreCase
            );
            Assert.Contains("@", sql, StringComparison.Ordinal);
        }
    }

    [Fact]
    [Trait("Req", "API-35")]
    public async Task Search_finds_rows_through_a_nullable_column()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);
        var local = person.Email.Split('@')[0];

        var found = await organization.ReadAsync(db =>
            db.Set<Account>()
                .WhereSearch(local.ToUpperInvariant(), a => a.Email)
                .Select(a => a.Id)
                .ToListAsync(Ct)
        );

        Assert.Equal([person.Id], found);
    }

    [Fact]
    [Trait("Req", "API-35")]
    public async Task Search_treats_wildcards_as_plain_text()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await organization.AddDepartmentAsync("Sales 100%", Ct);
        await organization.AddDepartmentAsync("Sales 1000", Ct);

        var found = await organization.ReadAsync(db =>
            db.Set<Department>()
                .WhereSearch("100%", d => d.Name)
                .Select(d => d.Name)
                .ToListAsync(Ct)
        );

        Assert.Equal(["Sales 100%"], found);
    }

    [Theory]
    [Trait("Req", "X-20")]
    [Trait("Req", "API-57")]
    [InlineData(2, 100)]
    [InlineData(100_000_000, 25)]
    [InlineData(int.MaxValue, 100)]
    public async Task A_page_past_the_end_has_no_items_and_the_real_total(int page, int pageSize)
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await organization.AddDepartmentAsync("Paging one", Ct);
        await organization.AddDepartmentAsync("Paging two", Ct);
        using var client = await AuthedClient.ForAsync(organization.Admin, Ct);

        using var response = await client.GetAsync(
            $"/api/v1/departments?page={page}&pageSize={pageSize}",
            Ct
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Empty(body.GetProperty("items").EnumerateArray());
        Assert.Equal(2, body.GetProperty("total").GetInt32());
        Assert.Equal(page, body.GetProperty("page").GetInt32());
    }

    // The statement without the parameter declarations ToQueryString writes above it.
    private static string StatementOf(string sql) =>
        string.Join(
            '\n',
            sql.Split('\n').Where(line => !line.StartsWith("--", StringComparison.Ordinal))
        );
}

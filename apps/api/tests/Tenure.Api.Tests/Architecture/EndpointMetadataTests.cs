using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Auth;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Endpoint and source guards (04-security.md ISO-17, AUTHZ-02; 07-testing.md TEST-21 to TEST-23).
/// Each rule also runs over a deliberately broken input, to show that it fails when it should.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class EndpointMetadataTests
{
    [Fact]
    [Trait("Req", "AUTHZ-02")]
    public void Every_endpoint_declares_one_known_policy_or_is_a_listed_anonymous_one()
    {
        Assert.Empty(
            EndpointRules.PolicyViolations(
                EndpointCatalog.All,
                EndpointCatalog.AllowList("allowed-anonymous-endpoints.txt")
            )
        );
    }

    [Fact]
    [Trait("Req", "ISO-17")]
    public void No_request_names_the_organization_or_an_audit_field()
    {
        Assert.Empty(EndpointRules.RequestMemberViolations(EndpointCatalog.All));
    }

    [Fact]
    [Trait("Req", "ISO-11")]
    public void Only_listed_files_bypass_the_organization_filter()
    {
        Assert.Empty(
            EndpointRules.FilterBypassViolations(
                SourceFiles(),
                EndpointCatalog.AllowList("allowed-filter-bypass.txt")
            )
        );
    }

    [Fact]
    [Trait("Req", "ISO-05")]
    public void Only_the_closed_list_enters_an_organization()
    {
        Assert.Empty(
            EndpointRules.TenantEnterViolations(
                SourceFiles(),
                EndpointCatalog.AllowList("allowed-tenant-enter.txt")
            )
        );
    }

    [Fact]
    [Trait("Req", "SEC-73")]
    public void No_response_schema_carries_a_secret()
    {
        var document = JsonElement.Parse(
            File.ReadAllText(Path.Combine(RepositoryPaths.Root, "contracts", "openapi.json"))
        );

        Assert.Empty(EndpointRules.ResponseSecretViolations(document));
    }

    [Fact]
    [Trait("Req", "AUTHZ-02")]
    public void Broken_endpoints_are_caught()
    {
        var broken = EndpointCatalog.Describe(BrokenEndpoints());

        var policy = EndpointRules
            .PolicyViolations(broken, EndpointCatalog.AllowList("allowed-anonymous-endpoints.txt"))
            .ToList();
        var members = EndpointRules.RequestMemberViolations(broken).ToList();

        Assert.Contains(policy, v =>
            v.StartsWith(
                "GET /api/v1/broken/{organizationId:guid}: policy (no declaration)",
                StringComparison.Ordinal
            )
        );
        Assert.Contains(policy, v =>
            v.StartsWith(
                "POST /api/v1/broken/anonymous: anonymous but not",
                StringComparison.Ordinal
            )
        );
        Assert.Contains(policy, v =>
            v.StartsWith("PUT /api/v1/broken/twice: policy (several", StringComparison.Ordinal)
        );
        Assert.Contains(policy, v =>
            v.StartsWith("DELETE /api/v1/broken/unknown: policy Everyone", StringComparison.Ordinal)
        );
        Assert.Contains(members, v =>
            v.Contains("request member organizationId", StringComparison.Ordinal)
        );
        Assert.Contains(members, v =>
            v.Contains("request member CreatedBy", StringComparison.Ordinal)
        );
    }

    [Fact]
    [Trait("Req", "ISO-11")]
    public void Broken_source_files_are_caught()
    {
        (string, string)[] files =
        [
            (
                "Features/Leave/ListLeave.cs",
                "var rows = db.Set<LeaveRequest>().IgnoreQueryFilters();"
            ),
            ("Features/Leave/Bulk.cs", "await db.Set<LeaveRequest>().ExecuteDeleteAsync(ct);"),
            ("Features/Leave/Raw.cs", "#pragma warning disable RS0030 // -- reason"),
            ("Features/Leave/Enter.cs", "tenant.Enter(request.OrganizationId);"),
            (
                "Features/Leave/Clean.cs",
                "// IgnoreQueryFilters is banned; this file does not call it."
            ),
        ];
        var empty = new HashSet<string>(StringComparer.Ordinal);

        var bypass = EndpointRules.FilterBypassViolations(files, empty).ToList();
        var enter = EndpointRules.TenantEnterViolations(files, empty).ToList();

        Assert.Equal(3, bypass.Count);
        Assert.DoesNotContain(bypass, v =>
            v.StartsWith("Features/Leave/Clean.cs", StringComparison.Ordinal)
        );
        Assert.Equal("Features/Leave/Enter.cs", Assert.Single(enter).Split(':')[0]);
    }

    private static IEnumerable<(string Path, string Text)> SourceFiles() =>
        Directory
            .EnumerateFiles(RepositoryPaths.Api, "*.cs", SearchOption.AllDirectories)
            .Where(path =>
                !path.Contains(
                    $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal
                )
                && !path.Contains(
                    $"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal
                )
            )
            .Select(path =>
                (
                    Path.GetRelativePath(RepositoryPaths.Api, path).Replace('\\', '/'),
                    File.ReadAllText(path)
                )
            );

    // A small application with one mistake per endpoint, built from the same framework pieces.
    private static List<Endpoint> BrokenEndpoints()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddAuthorization();
        var app = builder.Build();
        app.MapGet("/api/v1/broken/{organizationId:guid}", (Guid organizationId) =>
            Results.Ok(organizationId)
        );
        app.MapPost("/api/v1/broken/anonymous", (BrokenRequest request) => Results.Ok(request))
            .AllowAnonymous();
        app.MapPut("/api/v1/broken/twice", () => Results.Ok())
            .AllowAnonymous()
            .RequireAuthorization(Policies.Admin);
        app.MapDelete("/api/v1/broken/unknown", () => Results.Ok())
            .RequireAuthorization("Everyone");
        return ((IEndpointRouteBuilder)app)
            .DataSources.SelectMany(source => source.Endpoints)
            .ToList();
    }

    /// <summary>A request that carries an audit field, which SEC-83 forbids.</summary>
    public sealed record BrokenRequest(string Name, Guid CreatedBy);
}

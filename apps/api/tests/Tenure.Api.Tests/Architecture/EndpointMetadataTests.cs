using System.ComponentModel.DataAnnotations;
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
    [Trait("Req", "SEC-17")]
    public void Only_the_listed_endpoints_accept_a_password()
    {
        Assert.Empty(
            EndpointRules.PasswordViolations(
                EndpointCatalog.All,
                EndpointCatalog.AllowList("allowed-password-endpoints.txt")
            )
        );
    }

    [Fact]
    [Trait("Req", "SEC-45")]
    public void Every_request_string_and_collection_has_a_limit()
    {
        Assert.Empty(EndpointRules.LengthCapViolations(EndpointCatalog.All));
    }

    [Fact]
    [Trait("Req", "X-80")]
    public void Every_request_text_is_cleaned_before_validation()
    {
        Assert.Empty(EndpointRules.TextCleaningViolations(EndpointCatalog.All));
    }

    [Fact]
    [Trait("Req", "AUTHZ-07")]
    public void Only_access_and_the_listed_files_reference_the_account_kind()
    {
        Assert.Empty(
            EndpointRules.AccountKindViolations(
                SourceFiles(),
                EndpointCatalog.AllowList("allowed-account-kind.txt")
            )
        );
    }

    [Fact]
    [Trait("Req", "SEC-71")]
    public void No_committed_settings_file_holds_a_secret()
    {
        var files = SettingsFiles(RepositoryPaths.Root).ToList();

        Assert.NotEmpty(files);
        Assert.Empty(EndpointRules.SettingsSecretViolations(files));
    }

    [Fact]
    [Trait("Req", "SEC-71")]
    public void A_settings_file_with_a_secret_is_caught()
    {
        (string, string)[] files =
        [
            (
                "appsettings.json",
                """
                {
                  "ConnectionStrings": { "Tenure": "Host=db;Password=x" },
                  "Tenure": { "Smtp": { "Password": "" }, "Demo": { "ApiKey": "abc" } },
                  "Logging": { "LogLevel": { "Default": "Information" } }
                }
                """
            ),
        ];

        var violations = EndpointRules.SettingsSecretViolations(files).ToList();

        Assert.Equal(2, violations.Count);
        Assert.Contains(violations, v =>
            v.Contains("ConnectionStrings:Tenure", StringComparison.Ordinal)
        );
        Assert.Contains(violations, v =>
            v.Contains("Tenure:Demo:ApiKey", StringComparison.Ordinal)
        );
    }

    [Fact]
    [Trait("Req", "AUTHZ-07")]
    public void A_handler_reading_the_account_kind_is_caught()
    {
        (string, string)[] files =
        [
            ("Features/Leave/Approve.cs", "if (account.Kind == AccountKind.Admin) { }"),
            ("Features/Pay/List.cs", "if (user.HasCompensationPermission) { }"),
            ("Common/Auth/Access.cs", "account.Kind == AccountKind.Admin"),
            ("Features/Audit/Actions.cs", "ActivityAction.AccountKindChanged"),
        ];
        var empty = new HashSet<string>(StringComparer.Ordinal);

        var violations = EndpointRules.AccountKindViolations(files, empty).ToList();

        Assert.Equal(
            ["Features/Leave/Approve.cs", "Features/Pay/List.cs"],
            violations.Select(v => v.Split(':')[0]),
            StringComparer.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "AUTHZ-02")]
    public void Broken_endpoints_are_caught()
    {
        var (endpoints, services) = BrokenEndpoints();
        var broken = EndpointCatalog.Describe(endpoints, services);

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

        // Found by binding, whatever the type is called.
        Assert.Contains(members, v =>
            v.StartsWith(
                "PATCH /api/v1/broken/input: request member OrganizationId",
                StringComparison.Ordinal
            )
        );
        Assert.Equal(
            ["PATCH /api/v1/broken/input: request member NewPassword takes a password (SEC-17)"],
            EndpointRules.PasswordViolations(broken, new HashSet<string>(StringComparer.Ordinal)),
            StringComparer.Ordinal
        );
        Assert.Equal(
            [
                "PATCH /api/v1/broken/input: request member Note",
                "PATCH /api/v1/broken/input: request member Tags",
                "POST /api/v1/broken/anonymous: request member Name",
            ],
            EndpointRules
                .LengthCapViolations(broken)
                .Select(v => v.Split(" has no")[0])
                .Order(StringComparer.Ordinal),
            StringComparer.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "X-80")]
    public void Broken_request_text_is_caught()
    {
        var (endpoints, services) = BrokenEndpoints();
        var broken = EndpointCatalog.Describe(endpoints, services);

        Assert.Equal(
            [
                "PATCH /api/v1/broken/input: request member Note",
                "POST /api/v1/broken/anonymous: request member Name",
            ],
            EndpointRules
                .TextCleaningViolations(broken)
                .Select(v => v.Split(" is not")[0])
                .Order(StringComparer.Ordinal),
            StringComparer.Ordinal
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

    // Every committed appsettings*.json under apps/, outside build output and packages.
    private static IEnumerable<(string Path, string Text)> SettingsFiles(string root)
    {
        string[] skipped = ["node_modules", "bin", "obj", ".next", ".git"];
        var pending = new Stack<string>([Path.Combine(root, "apps")]);
        while (pending.TryPop(out var folder))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "appsettings*.json"))
            {
                yield return (
                    Path.GetRelativePath(root, file).Replace('\\', '/'),
                    File.ReadAllText(file)
                );
            }

            foreach (
                var child in Directory
                    .EnumerateDirectories(folder)
                    .Where(d => !skipped.Contains(Path.GetFileName(d), StringComparer.Ordinal))
            )
            {
                pending.Push(child);
            }
        }
    }

    // A small application with one mistake per endpoint, built from the same framework pieces.
    private static (List<Endpoint> Endpoints, IServiceProvider Services) BrokenEndpoints()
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
        app.MapPatch("/api/v1/broken/input", (BrokenInput input) => Results.Ok(input))
            .RequireAuthorization(Policies.Admin);
        var endpoints = ((IEndpointRouteBuilder)app)
            .DataSources.SelectMany(source => source.Endpoints)
            .ToList();
        return (endpoints, app.Services);
    }

    /// <summary>A request that carries an audit field, which SEC-83 forbids.</summary>
    public sealed record BrokenRequest(string Name, Guid CreatedBy);

    /// <summary>
    /// A body whose type name does not end in "Request": it names the organization (ISO-17), sets
    /// a password (SEC-17), and has a string and a list without a limit (SEC-45), and a text
    /// that is not cleaned (X-80).
    /// </summary>
    public sealed record BrokenInput
    {
        public Guid OrganizationId { get; init; }

        [StringLength(128)]
        public string? NewPassword { get; init; }

        public string? Note { get; init; }

        public IReadOnlyList<string> Tags { get; init; } = [];
    }
}

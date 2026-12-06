using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Auth;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>One endpoint as the structural tests see it.</summary>
public sealed record EndpointInfo(
    string Method,
    string Route,
    string Policy,
    RouteEndpoint Endpoint
)
{
    public const string Anonymous = "Anonymous";

    public override string ToString() => $"{Method} {Route}";
}

/// <summary>
/// The API's endpoints, read from the endpoint data source of an in-memory host that never
/// opens a database connection, so the structural tests need no test server (TEST-13).
/// </summary>
public static class EndpointCatalog
{
    private const string NoDatabase = "Host=127.0.0.1;Port=1;Database=none;Timeout=1";

    private static readonly Lazy<ApiFactory> Host = new(() => new ApiFactory(NoDatabase));

    public static IReadOnlyList<EndpointInfo> All { get; } =
        Describe(Host.Value.Services.GetRequiredService<EndpointDataSource>().Endpoints);

    public static IReadOnlyList<EndpointInfo> Describe(IEnumerable<Endpoint> endpoints) =>
        [
            .. endpoints
                .OfType<RouteEndpoint>()
                .SelectMany(endpoint =>
                    (
                        endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["*"]
                    ).Select(method => new EndpointInfo(
                        method,
                        "/" + (endpoint.RoutePattern.RawText ?? "").Trim('/'),
                        PolicyOf(endpoint),
                        endpoint
                    ))
                )
                .OrderBy(e => e.Route, StringComparer.Ordinal)
                .ThenBy(e => e.Method, StringComparer.Ordinal),
        ];

    /// <summary>The named policy, "Anonymous", or a description of what is wrong (AUTHZ-02).</summary>
    public static string PolicyOf(Endpoint endpoint)
    {
        var anonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
        var policies = endpoint
            .Metadata.GetOrderedMetadata<IAuthorizeData>()
            .Select(a => a.Policy ?? "(default)")
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return (anonymous, policies.Count) switch
        {
            (true, 0) => EndpointInfo.Anonymous,
            (false, 1) => policies[0],
            (false, 0) => "(no declaration)",
            _ =>
                $"(several declarations: {(anonymous ? "anonymous, " : "")}{string.Join(", ", policies)})",
        };
    }

    public static bool IsKnownPolicy(string policy) =>
        string.Equals(policy, EndpointInfo.Anonymous, StringComparison.Ordinal)
        || Policies.All.Contains(policy, StringComparer.Ordinal);

    /// <summary>The non-comment lines of an allow-list file in this folder.</summary>
    public static IReadOnlySet<string> AllowList(string fileName) =>
        File.ReadAllLines(Path.Combine(RepositoryPaths.Architecture, fileName))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && line[0] != '#')
            .ToHashSet(StringComparer.Ordinal);
}

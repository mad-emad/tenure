using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Auth;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// One endpoint as the structural tests see it. <paramref name="Bound"/> holds the handler
/// parameters the framework binds from the request (route, query, header, body or form;
/// <c>[AsParameters]</c> expanded), read from the endpoint's binding metadata.
/// </summary>
public sealed record EndpointInfo(
    string Method,
    string Route,
    string Policy,
    RouteEndpoint Endpoint,
    IReadOnlyList<ParameterInfo> Bound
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

    // Types the framework supplies itself, never from the request.
    private static readonly Type[] Special =
    [
        typeof(HttpContext),
        typeof(HttpRequest),
        typeof(HttpResponse),
        typeof(CancellationToken),
        typeof(ClaimsPrincipal),
        typeof(Stream),
        typeof(System.IO.Pipelines.PipeReader),
    ];

    public static IReadOnlyList<EndpointInfo> All { get; } =
        Describe(
            Host.Value.Services.GetRequiredService<EndpointDataSource>().Endpoints,
            Host.Value.Services
        );

    public static IReadOnlyList<EndpointInfo> Describe(
        IEnumerable<Endpoint> endpoints,
        IServiceProvider services
    ) =>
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
                        endpoint,
                        BoundParameters(endpoint, services)
                    ))
                )
                .OrderBy(e => e.Route, StringComparer.Ordinal)
                .ThenBy(e => e.Method, StringComparer.Ordinal),
        ];

    // Every parameter of the binding metadata except the ones the framework or the container
    // supplies, which is how minimal APIs decide what comes from the request.
    private static List<ParameterInfo> BoundParameters(Endpoint endpoint, IServiceProvider services)
    {
        var isService = services.GetRequiredService<IServiceProviderIsService>();
        return
        [
            .. endpoint
                .Metadata.OfType<IParameterBindingMetadata>()
                .Select(p => p.ParameterInfo)
                .Where(p =>
                    !Special.Contains(p.ParameterType)
                    && p.GetCustomAttribute<FromServicesAttribute>() is null
                    && p.GetCustomAttribute<FromKeyedServicesAttribute>() is null
                    && !isService.IsService(p.ParameterType)
                ),
        ];
    }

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

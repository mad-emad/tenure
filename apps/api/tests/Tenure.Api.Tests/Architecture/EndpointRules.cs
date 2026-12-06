using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The checks of 04-security.md ISO-17 and AUTHZ-02 as plain functions, so the tests can run
/// them over the real API and over deliberately broken input.
/// </summary>
public static partial class EndpointRules
{
    // SEC-83 and TEST-22: the organization and audit fields never come from a request.
    private static readonly string[] ForbiddenRequestNames =
    [
        "createdBy",
        "updatedBy",
        "createdAt",
        "updatedAt",
        "actorId",
        "occurredAt",
    ];

    // SEC-73: no response schema carries a secret.
    private static readonly HashSet<string> ForbiddenResponseNames = new(StringComparer.Ordinal)
    {
        "password",
        "passwordHash",
        "securityStamp",
        "concurrencyStamp",
        "tokenHash",
        "token",
    };

    /// <summary>AUTHZ-02: one known policy or the anonymous marker, and anonymous only from the list.</summary>
    public static IEnumerable<string> PolicyViolations(
        IEnumerable<EndpointInfo> endpoints,
        IReadOnlySet<string> allowedAnonymous
    )
    {
        foreach (var endpoint in endpoints)
        {
            if (!EndpointCatalog.IsKnownPolicy(endpoint.Policy))
            {
                yield return $"{endpoint}: policy {endpoint.Policy} is not one of AUTHZ-03";
            }
            else if (
                string.Equals(endpoint.Policy, EndpointInfo.Anonymous, StringComparison.Ordinal)
                && !allowedAnonymous.Contains(endpoint.ToString())
            )
            {
                yield return $"{endpoint}: anonymous but not in allowed-anonymous-endpoints.txt";
            }
        }
    }

    /// <summary>ISO-17, TEST-22, SEC-83: no parameter or request member names the organization or an audit field.</summary>
    public static IEnumerable<string> RequestMemberViolations(IEnumerable<EndpointInfo> endpoints)
    {
        foreach (var endpoint in endpoints)
        {
            if (endpoint.Endpoint.Metadata.GetMetadata<MethodInfo>() is not { } handler)
            {
                continue;
            }

            foreach (var parameter in handler.GetParameters())
            {
                var bound = IsRequestShape(parameter);
                var names = bound
                    ? NamesOf(parameter.Name ?? "", parameter.ParameterType, depth: 0)
                    : [parameter.Name ?? ""];
                foreach (var name in names)
                {
                    if (IsForbidden(name))
                    {
                        yield return $"{endpoint}: request member {name} must come from the session";
                    }
                }
            }
        }
    }

    /// <summary>TEST-23, ISO-11: filter bypasses, ISO-10 symbols and RS0030 suppressions only in listed files.</summary>
    public static IEnumerable<string> FilterBypassViolations(
        IEnumerable<(string Path, string Text)> files,
        IReadOnlySet<string> allowed
    ) =>
        files
            .Where(f => !allowed.Contains(f.Path) && BypassPattern().IsMatch(f.Text))
            .Select(f =>
                $"{f.Path}: bypasses the organization filter or suppresses RS0030 (ISO-11)"
            );

    /// <summary>ISO-05, ISO-17: only the closed list of callers enters an organization.</summary>
    public static IEnumerable<string> TenantEnterViolations(
        IEnumerable<(string Path, string Text)> files,
        IReadOnlySet<string> allowed
    ) =>
        files
            .Where(f =>
                !allowed.Contains(f.Path)
                && !string.Equals(
                    f.Path,
                    "Common/Tenancy/TenantContext.cs",
                    StringComparison.Ordinal
                )
                && EnterPattern().IsMatch(f.Text)
            )
            .Select(f =>
                $"{f.Path}: calls TenantContext.Enter but is not on the closed list of ISO-05"
            );

    /// <summary>SEC-73: response schemas of the OpenAPI document never name a secret.</summary>
    public static IEnumerable<string> ResponseSecretViolations(JsonElement document)
    {
        var schemas = document.GetProperty("components").GetProperty("schemas");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<JsonElement>();
        foreach (var path in document.GetProperty("paths").EnumerateObject())
        {
            foreach (
                var operation in path
                    .Value.EnumerateObject()
                    .Where(o => o.Value.TryGetProperty("responses", out _))
            )
            {
                foreach (var response in operation.Value.GetProperty("responses").EnumerateObject())
                {
                    if (response.Value.TryGetProperty("content", out var content))
                    {
                        foreach (var media in content.EnumerateObject())
                        {
                            pending.Push(media.Value);
                        }
                    }
                }
            }
        }

        while (pending.TryPop(out var node))
        {
            foreach (var violation in Visit(node, schemas, seen, pending))
            {
                yield return violation;
            }
        }
    }

    private static IEnumerable<string> Visit(
        JsonElement node,
        JsonElement schemas,
        HashSet<string> seen,
        Stack<JsonElement> pending
    )
    {
        if (node.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in node.EnumerateArray())
            {
                pending.Push(item);
            }

            yield break;
        }

        if (node.ValueKind != JsonValueKind.Object)
        {
            yield break;
        }

        foreach (var member in node.EnumerateObject())
        {
            if (string.Equals(member.Name, "$ref", StringComparison.Ordinal))
            {
                var name = member.Value.GetString()!.Split('/')[^1];
                if (seen.Add(name))
                {
                    pending.Push(schemas.GetProperty(name));
                }
            }
            else if (string.Equals(member.Name, "properties", StringComparison.Ordinal))
            {
                foreach (var property in member.Value.EnumerateObject())
                {
                    if (ForbiddenResponseNames.Contains(property.Name))
                    {
                        yield return $"a response schema has a property named {property.Name} (SEC-73)";
                    }

                    pending.Push(property.Value);
                }
            }
            else
            {
                pending.Push(member.Value);
            }
        }
    }

    // Bound from the request: a simple value, a type named *Request, or [AsParameters]. Services
    // of the API (the context, the current user) are injected, never bound, so they are skipped.
    private static bool IsRequestShape(ParameterInfo parameter)
    {
        var type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
        return type.Assembly != typeof(Program).Assembly
            || type.Name.EndsWith("Request", StringComparison.Ordinal)
            || parameter.GetCustomAttribute<AsParametersAttribute>() is not null;
    }

    private static bool IsForbidden(string name) =>
        name.EndsWith("organizationId", StringComparison.OrdinalIgnoreCase)
        || ForbiddenRequestNames.Contains(name, StringComparer.OrdinalIgnoreCase);

    // A parameter's own name, and for a request type of the API, its members and theirs.
    private static IEnumerable<string> NamesOf(string name, Type type, int depth)
    {
        yield return name;
        var element = Nullable.GetUnderlyingType(type) ?? type;
        if (element.IsArray)
        {
            element = element.GetElementType()!;
        }
        else if (
            element.IsGenericType
            && typeof(System.Collections.IEnumerable).IsAssignableFrom(element)
        )
        {
            element = element.GetGenericArguments()[^1];
        }

        if (
            depth > 3
            || element.IsEnum
            || element.Namespace?.StartsWith("Tenure.", StringComparison.Ordinal) != true
        )
        {
            yield break;
        }

        foreach (var property in element.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            foreach (var nested in NamesOf(property.Name, property.PropertyType, depth + 1))
            {
                yield return nested;
            }
        }
    }

    [GeneratedRegex(
        @"\.(IgnoreQueryFilters|FromSql\w*|SqlQuery\w*|ExecuteSql\w*|ExecuteUpdate\w*|ExecuteDelete\w*)\b|#pragma\s+warning\s+disable[^\n]*\bRS0030\b|SuppressMessage\([^)]*RS0030",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex BypassPattern();

    [GeneratedRegex(@"\.Enter\(", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EnterPattern();
}

using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The checks of 04-security.md ISO-17, AUTHZ-02, AUTHZ-07, SEC-17, SEC-45 and SEC-71, and of
/// X-80, as plain functions, so the tests can run them over the real API and over deliberately
/// broken input.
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

    // SEC-71: a committed settings value under one of these key names is a secret.
    private static readonly string[] SecretKeyWords =
    [
        "ConnectionString",
        "Password",
        "Secret",
        "Key",
        "Token",
    ];

    // AUTHZ-07: the files the requirement itself names.
    private static readonly string[] AccountKindReaders =
    [
        "Common/Auth/Access.cs",
        "Common/Auth/Policies.cs",
        "Common/Auth/SessionValidation.cs",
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
            foreach (var member in endpoint.Bound.SelectMany(MembersOf))
            {
                if (IsForbidden(member.Name))
                {
                    yield return $"{endpoint}: request member {member.Name} must come from the session";
                }
            }
        }
    }

    /// <summary>SEC-17: only the listed endpoints accept a password.</summary>
    public static IEnumerable<string> PasswordViolations(
        IEnumerable<EndpointInfo> endpoints,
        IReadOnlySet<string> allowed
    )
    {
        foreach (var endpoint in endpoints.Where(e => !allowed.Contains(e.ToString())))
        {
            foreach (var member in endpoint.Bound.SelectMany(MembersOf))
            {
                if (member.Name.Contains("password", StringComparison.OrdinalIgnoreCase))
                {
                    yield return $"{endpoint}: request member {member.Name} takes a password (SEC-17)";
                }
            }
        }
    }

    /// <summary>SEC-45: every string member has a maximum length and every collection a maximum count.</summary>
    public static IEnumerable<string> LengthCapViolations(IEnumerable<EndpointInfo> endpoints)
    {
        foreach (var endpoint in endpoints)
        {
            foreach (var member in endpoint.Bound.SelectMany(MembersOf))
            {
                var type = Nullable.GetUnderlyingType(member.Type) ?? member.Type;
                var capped =
                    member.Source.IsDefined(typeof(StringLengthAttribute), inherit: true)
                    || member.Source.IsDefined(typeof(MaxLengthAttribute), inherit: true)
                    || member.Source.IsDefined(typeof(LengthAttribute), inherit: true);
                if ((type == typeof(string) || IsCollection(type)) && !capped)
                {
                    yield return $"{endpoint}: request member {member.Name} has no length or count limit (SEC-45)";
                }
            }
        }
    }

    /// <summary>
    /// X-80: every string member of a request record is cleaned by <c>TextInput.Clean</c> in its
    /// setter, so validation sees the cleaned value. Passwords are secrets, not text, and are left
    /// as sent.
    /// </summary>
    public static IEnumerable<string> TextCleaningViolations(IEnumerable<EndpointInfo> endpoints)
    {
        foreach (var endpoint in endpoints)
        {
            foreach (var member in endpoint.Bound.SelectMany(MembersOf))
            {
                if (
                    member.Source is PropertyInfo { SetMethod: { } setter } property
                    && property.PropertyType == typeof(string)
                    && !member.Name.Contains("password", StringComparison.OrdinalIgnoreCase)
                    && !CleansText(property, setter)
                )
                {
                    yield return $"{endpoint}: request member {member.Name} is not cleaned with TextInput.Clean (X-80)";
                }
            }
        }
    }

    private static bool CleansText(PropertyInfo property, MethodInfo setter)
    {
        var instance = RuntimeHelpers.GetUninitializedObject(property.ReflectedType!);
        setter.Invoke(instance, [" a\r\nb\0 "]);
        return string.Equals(
            property.GetValue(instance) as string,
            "a\nb",
            StringComparison.Ordinal
        );
    }

    /// <summary>AUTHZ-07: the account kind and the compensation flag are referenced only where allowed.</summary>
    public static IEnumerable<string> AccountKindViolations(
        IEnumerable<(string Path, string Text)> files,
        IReadOnlySet<string> allowed
    ) =>
        files
            .Where(f =>
                !AccountKindReaders.Contains(f.Path, StringComparer.Ordinal)
                && !allowed.Contains(f.Path)
                && !f.Path.StartsWith("Common/Persistence/Migrations/", StringComparison.Ordinal)
                && AccountKindPattern().IsMatch(f.Text)
            )
            .Select(f =>
                $"{f.Path}: references the account kind or the compensation flag outside Access (AUTHZ-07)"
            );

    /// <summary>SEC-71: no committed settings file holds a non-empty value under a secret's key.</summary>
    public static IEnumerable<string> SettingsSecretViolations(
        IEnumerable<(string Path, string Text)> files
    )
    {
        var options = new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };
        foreach (var (path, text) in files)
        {
            using var document = JsonDocument.Parse(text, options);
            foreach (var key in SecretValues(document.RootElement, ""))
            {
                yield return $"{path}: {key} holds a value; secrets come from the environment (SEC-71)";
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

    // The configuration paths (Section:Key) of non-empty leaf values under a secret's key name.
    private static IEnumerable<string> SecretValues(JsonElement node, string path)
    {
        if (node.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in node.EnumerateObject())
            {
                var child = path.Length == 0 ? property.Name : $"{path}:{property.Name}";
                foreach (var found in SecretValues(property.Value, child))
                {
                    yield return found;
                }
            }
        }
        else if (node.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in node.EnumerateArray())
            {
                foreach (var found in SecretValues(item, $"{path}:{index++}"))
                {
                    yield return found;
                }
            }
        }
        else if (
            node.ValueKind is not (JsonValueKind.Null or JsonValueKind.False)
            && !(node.ValueKind == JsonValueKind.String && node.GetString() is { Length: 0 })
            && path.Split(':')
                .Any(segment =>
                    SecretKeyWords.Any(word =>
                        segment.Contains(word, StringComparison.OrdinalIgnoreCase)
                    )
                )
        )
        {
            yield return path;
        }
    }

    private static bool IsForbidden(string name) =>
        name.EndsWith("organizationId", StringComparison.OrdinalIgnoreCase)
        || ForbiddenRequestNames.Contains(name, StringComparer.OrdinalIgnoreCase);

    private static bool IsCollection(Type type) =>
        type != typeof(string) && typeof(System.Collections.IEnumerable).IsAssignableFrom(type);

    private sealed record Member(string Name, Type Type, ICustomAttributeProvider Source);

    private static IEnumerable<Member> MembersOf(ParameterInfo parameter) =>
        MembersOf(new Member(parameter.Name ?? "", parameter.ParameterType, parameter), depth: 0);

    // A bound parameter itself, and for a request type of the API, its settable members and theirs.
    private static IEnumerable<Member> MembersOf(Member member, int depth)
    {
        yield return member;
        var element = Nullable.GetUnderlyingType(member.Type) ?? member.Type;
        if (element.IsArray)
        {
            element = element.GetElementType()!;
        }
        else if (element.IsGenericType && IsCollection(element))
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

        foreach (
            var property in element
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.SetMethod is not null)
        )
        {
            foreach (
                var nested in MembersOf(
                    new Member(property.Name, property.PropertyType, property),
                    depth + 1
                )
            )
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

    [GeneratedRegex(
        @"\b(AccountKind|HasCompensationPermission)\b",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex AccountKindPattern();
}

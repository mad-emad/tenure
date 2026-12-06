using System.Text.Json;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The completeness step of the two-organization sweep (04-security.md ISO-18 step 8, TEST-26):
/// every id in a route or a request body of the committed OpenAPI document has a type in the
/// modules' sweep maps, so a new endpoint cannot be left out of the sweep silently.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class SweepMapTests
{
    [Fact]
    [Trait("Req", "ISO-18")]
    public void Every_route_id_and_body_id_has_a_type_in_the_sweep_map()
    {
        var routes = SweepMaps.All.SelectMany(m => m.Routes.Keys).ToHashSet(StringComparer.Ordinal);
        var members = SweepMaps
            .All.SelectMany(m => m.Members.Keys)
            .ToHashSet(StringComparer.Ordinal);
        var document = JsonElement.Parse(
            File.ReadAllText(Path.Combine(RepositoryPaths.Root, "contracts", "openapi.json"))
        );

        var unknown = RouteIds(document)
            .Where(r => !routes.Contains(r))
            .Select(r => $"route {r}: add it to the module's SweepMap.cs Routes")
            .Concat(
                BodyIds(document)
                    .Where(m => !members.Contains(m))
                    .Select(m => $"member {m}: add it to the module's SweepMap.cs Members")
            )
            .Distinct(StringComparer.Ordinal);

        Assert.Empty(unknown);
    }

    [Fact]
    [Trait("Req", "ISO-18")]
    public void No_key_is_in_two_maps()
    {
        var keys = SweepMaps
            .All.SelectMany(m => m.Routes.Keys.Concat(m.Members.Keys.Select(k => "member " + k)))
            .GroupBy(k => k, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        Assert.Empty(keys);
    }

    // "/api/v1/employees/{employeeId}/documents/{id}" gives "/api/v1/employees" and
    // "/api/v1/employees/{employeeId}/documents": the route up to each id parameter.
    private static IEnumerable<string> RouteIds(JsonElement document)
    {
        foreach (var path in document.GetProperty("paths").EnumerateObject())
        {
            var ids = path
                .Value.EnumerateObject()
                .Where(o => o.Value.ValueKind == JsonValueKind.Object)
                .SelectMany(o =>
                    o.Value.TryGetProperty("parameters", out var parameters)
                        ? parameters.EnumerateArray()
                        : []
                )
                .Where(p =>
                    string.Equals(p.GetProperty("in").GetString(), "path", StringComparison.Ordinal)
                    && IsUuid(p.GetProperty("schema"))
                )
                .Select(p => p.GetProperty("name").GetString()!)
                .ToHashSet(StringComparer.Ordinal);
            foreach (var id in ids)
            {
                var at = path.Name.IndexOf($"/{{{id}}}", StringComparison.Ordinal);
                yield return path.Name[..at];
            }
        }
    }

    private static IEnumerable<string> BodyIds(JsonElement document)
    {
        var schemas = document.GetProperty("components").GetProperty("schemas");
        foreach (var path in document.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in path.Value.EnumerateObject())
            {
                if (
                    operation.Value.ValueKind != JsonValueKind.Object
                    || !operation.Value.TryGetProperty("requestBody", out var body)
                )
                {
                    continue;
                }

                foreach (var media in body.GetProperty("content").EnumerateObject())
                {
                    foreach (
                        var member in IdMembers(
                            media.Value.GetProperty("schema"),
                            schemas,
                            depth: 0
                        )
                    )
                    {
                        yield return member;
                    }
                }
            }
        }
    }

    private static IEnumerable<string> IdMembers(JsonElement schema, JsonElement schemas, int depth)
    {
        schema = Resolve(schema, schemas);
        if (depth > 4 || !schema.TryGetProperty("properties", out var properties))
        {
            yield break;
        }

        foreach (var property in properties.EnumerateObject())
        {
            var value = Resolve(property.Value, schemas);
            var item = value.TryGetProperty("items", out var items)
                ? Resolve(items, schemas)
                : value;
            if (IsUuid(item))
            {
                yield return property.Name;
            }
            else
            {
                foreach (var nested in IdMembers(item, schemas, depth + 1))
                {
                    yield return nested;
                }
            }
        }
    }

    private static JsonElement Resolve(JsonElement schema, JsonElement schemas) =>
        schema.TryGetProperty("$ref", out var reference)
            ? schemas.GetProperty(reference.GetString()!.Split('/')[^1])
            : schema;

    private static bool IsUuid(JsonElement schema) =>
        schema.TryGetProperty("format", out var format)
        && string.Equals(format.GetString(), "uuid", StringComparison.Ordinal);
}

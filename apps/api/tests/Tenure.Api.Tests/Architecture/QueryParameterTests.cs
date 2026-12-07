using System.Text.Json;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Query parameters are camelCase in the contract (05-architecture.md API-57 to API-59), so the
/// generated parameter types match the names the web app sends. Binding accepts them, as the list
/// tests of each module show (for example <c>?pageSize=2&amp;page=2</c> for departments).
/// </summary>
[Trait("Kind", "Unit")]
public sealed class QueryParameterTests
{
    [Fact]
    [Trait("Req", "API-59")]
    public void Every_query_parameter_is_camel_case()
    {
        var document = JsonElement.Parse(
            File.ReadAllText(Path.Combine(RepositoryPaths.Root, "contracts", "openapi.json"))
        );

        var names = document
            .GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Where(o => o.Value.TryGetProperty("parameters", out _))
            .SelectMany(o => o.Value.GetProperty("parameters").EnumerateArray())
            .Where(p =>
                string.Equals(p.GetProperty("in").GetString(), "query", StringComparison.Ordinal)
            )
            .Select(p => p.GetProperty("name").GetString() ?? "")
            .ToList();

        Assert.Contains("pageSize", names, StringComparer.Ordinal);
        Assert.DoesNotContain(names, name => name.Length == 0 || char.IsUpper(name[0]));
    }

    [Fact]
    [Trait("Req", "API-59")]
    public void Every_list_that_takes_q_says_what_it_searches()
    {
        var document = JsonElement.Parse(
            File.ReadAllText(Path.Combine(RepositoryPaths.Root, "contracts", "openapi.json"))
        );

        var lists = document
            .GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Where(o =>
                o.Value.TryGetProperty("parameters", out var parameters)
                && parameters
                    .EnumerateArray()
                    .Any(p =>
                        string.Equals(
                            p.GetProperty("name").GetString(),
                            "q",
                            StringComparison.Ordinal
                        )
                    )
            )
            .ToList();
        var undocumented = lists
            .Where(o =>
                !o.Value.TryGetProperty("description", out var description)
                || description.GetString()?.Contains("`q` searches", StringComparison.Ordinal)
                    != true
            )
            .Select(o => o.Value.GetProperty("operationId").GetString());

        Assert.NotEmpty(lists);
        Assert.Empty(undocumented);
    }
}

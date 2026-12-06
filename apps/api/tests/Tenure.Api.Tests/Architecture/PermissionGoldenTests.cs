using Microsoft.Extensions.Configuration;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The access table rendered from the endpoint metadata equals the checked-in
/// <c>permissions.golden.txt</c> (07-testing.md TEST-24). With <c>TENURE_UPDATE_GOLDEN=1</c>, as
/// <c>pnpm gen:api</c> runs it, the test rewrites the file instead.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class PermissionGoldenTests
{
    private static string GoldenPath =>
        Path.Combine(RepositoryPaths.Architecture, "permissions.golden.txt");

    [Fact]
    [Trait("Req", "TEST-24")]
    public void Access_table_matches_the_golden_file()
    {
        var rendered = Render(EndpointCatalog.All);

        if (UpdateMode())
        {
            File.WriteAllText(GoldenPath, rendered);
            return;
        }

        Assert.True(
            File.Exists(GoldenPath),
            "permissions.golden.txt is missing; run pnpm gen:api to create it."
        );
        Assert.Equal(rendered, File.ReadAllText(GoldenPath));
    }

    public static string Render(IEnumerable<EndpointInfo> endpoints) =>
        string.Concat(
            endpoints
                .OrderBy(e => e.Route, StringComparer.Ordinal)
                .ThenBy(e => e.Method, StringComparer.Ordinal)
                .Select(e => $"{e.Method} {e.Route} {e.Policy}\n")
        );

    private static bool UpdateMode() =>
        string.Equals(
            new ConfigurationBuilder().AddEnvironmentVariables().Build()["TENURE_UPDATE_GOLDEN"],
            "1",
            StringComparison.Ordinal
        );
}

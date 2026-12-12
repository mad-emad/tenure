using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Every private file kind has exactly one module read rule (04-security.md SEC-52, API-04). A
/// missing rule silently falls back to Admin only, so owners lose their own files; a duplicate
/// makes every download of that kind fail.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class FileReadRuleCoverageTests
{
    [Fact]
    [Trait("Req", "SEC-52")]
    public async Task Every_private_file_kind_has_exactly_one_read_rule()
    {
        await using var api = new ApiFactory(await TestDatabase.SharedAsync());
        using var scope = api.Services.CreateScope();
        var registered = scope
            .ServiceProvider.GetServices<IFileReadRule>()
            .GroupBy(rule => rule.OwnerKind)
            .ToDictionary(group => group.Key, group => group.Count());

        var problems = Enum.GetValues<FileOwnerKind>()
            .Where(kind => !FileReadRules.IsPublic(kind))
            .Select(kind => (Kind: kind, Count: registered.GetValueOrDefault(kind)))
            .Where(entry => entry.Count != 1)
            .Select(entry => $"{entry.Kind}: {entry.Count} rules");

        Assert.Empty(problems);
    }

    [Fact]
    [Trait("Req", "SEC-52")]
    public async Task No_read_rule_is_registered_for_a_public_file_kind()
    {
        await using var api = new ApiFactory(await TestDatabase.SharedAsync());
        using var scope = api.Services.CreateScope();

        Assert.DoesNotContain(scope.ServiceProvider.GetServices<IFileReadRule>(), rule =>
            FileReadRules.IsPublic(rule.OwnerKind)
        );
    }
}

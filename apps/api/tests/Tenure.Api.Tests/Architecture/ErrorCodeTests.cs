using System.Reflection;
using System.Text.RegularExpressions;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Tests.Architecture;

/// <summary>The error catalogue's shape (05-architecture.md API-16).</summary>
[Trait("Kind", "Unit")]
public sealed partial class ErrorCodeTests
{
    // The modules of 05-architecture.md §2.2; their lower-case names are the code prefixes.
    public static readonly IReadOnlyList<string> Modules =
    [
        "Identity",
        "Setup",
        "Organization",
        "People",
        "Attendance",
        "Leave",
        "Compensation",
        "Expenses",
        "Assets",
        "Documents",
        "Hiring",
        "Exits",
        "Announcements",
        "Praise",
        "Notifications",
        "Activity",
        "Dashboard",
        "Demo",
    ];

    private static readonly HashSet<int> Statuses =
    [
        400,
        401,
        403,
        404,
        409,
        413,
        415,
        422,
        429,
        500,
        503,
    ];

    [Fact]
    [Trait("Req", "API-16")]
    public void Every_code_has_the_prefix_of_its_file_and_an_allowed_status()
    {
        var violations = Declared().SelectMany(e => Violations(e.Owner, e.Code));

        Assert.Empty(violations);
    }

    [Fact]
    [Trait("Req", "API-16")]
    public void No_code_is_declared_twice_with_one_status()
    {
        var duplicates = Declared()
            .GroupBy(e => (e.Code.Code, e.Code.Status))
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key.Code} {g.Key.Status}");

        Assert.Empty(duplicates);
    }

    [Fact]
    [Trait("Req", "API-16")]
    public void Only_a_rule_and_its_re_check_share_a_code()
    {
        var violations = Declared()
            .GroupBy(e => e.Code.Code, StringComparer.Ordinal)
            .Select(g =>
                (g.Key, Statuses: g.Select(e => e.Code.Status).Distinct().Order().ToList())
            )
            .Where(g => g.Statuses.Count > 1 && g.Statuses is not [409, 422])
            .Select(g => $"{g.Key}: {string.Join(", ", g.Statuses)}");

        Assert.Empty(violations);
    }

    [Fact]
    [Trait("Req", "API-16")]
    public void Wrong_prefixes_and_statuses_are_caught()
    {
        Assert.NotEmpty(Violations(typeof(CommonErrors), ErrorCode.Create("identity.x", 400, "x")));
        Assert.NotEmpty(Violations(typeof(CommonErrors), ErrorCode.Create("common.x", 418, "x")));
        Assert.NotEmpty(
            Violations(typeof(CommonErrors), ErrorCode.Create("common.BadCase", 400, "x"))
        );
        Assert.Empty(Violations(typeof(CommonErrors), ErrorCode.Create("common.x_y", 400, "x")));
    }

    private static IEnumerable<(Type Owner, ErrorCode Code)> Declared() =>
        typeof(ErrorCode)
            .Assembly.GetTypes()
            .SelectMany(type =>
                type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    .Where(f => f.FieldType == typeof(ErrorCode))
                    .Select(f => (type, (ErrorCode)f.GetValue(null)!))
            );

    private static IEnumerable<string> Violations(Type owner, ErrorCode code)
    {
        var match = CodePattern().Match(code.Code);
        if (!match.Success)
        {
            yield return $"{code.Code}: not <prefix>.<reason> in snake_case";
            yield break;
        }

        var prefix = match.Groups["prefix"].Value;
        var expected = ExpectedPrefixes(owner);
        if (!expected.Contains(prefix, StringComparer.Ordinal))
        {
            yield return $"{code.Code}: declared in {owner.Name}, which allows {string.Join(" or ", expected)}";
        }

        if (!Statuses.Contains(code.Status))
        {
            yield return $"{code.Code}: status {code.Status} is not allowed";
        }
    }

    private static IReadOnlyList<string> ExpectedPrefixes(Type owner) =>
        owner.Name switch
        {
            nameof(CommonErrors) => ["common"],
            "AccessErrors" => [.. Modules.Select(m => m.ToLowerInvariant())],
            _ when owner.Name.EndsWith("Errors", StringComparison.Ordinal)
                    && Modules.Contains(owner.Name[..^"Errors".Length], StringComparer.Ordinal)
                    && string.Equals(
                        owner.Namespace,
                        $"Tenure.Api.Features.{owner.Name[..^"Errors".Length]}",
                        StringComparison.Ordinal
                    ) => [owner.Name[..^"Errors".Length].ToLowerInvariant()],
            _ => ["(no prefix: codes live in CommonErrors, AccessErrors or <Module>Errors)"],
        };

    [GeneratedRegex(
        "^(?<prefix>[a-z][a-z0-9]*(_[a-z0-9]+)*)\\.[a-z][a-z0-9]*(_[a-z0-9]+)*$",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex CodePattern();
}

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Features.Setup;

namespace Tenure.Api.Tests.Features.Setup;

/// <summary>The setup code (04-security.md SEC-32, 08-self-hosting.md HOST-52, HOST-53, HOST-57).</summary>
[Trait("Kind", "Unit")]
public sealed class SetupCodeTests
{
    [Fact]
    [Trait("Req", "HOST-52")]
    public void Generated_code_is_twenty_crockford_characters_in_five_groups()
    {
        var code = SetupCode.Generate();

        Assert.Matches("^[0-9A-HJKMNP-TV-Z]{4}(-[0-9A-HJKMNP-TV-Z]{4}){4}$", code);
        Assert.NotEqual(code, SetupCode.Generate(), StringComparer.Ordinal);
    }

    [Fact]
    [Trait("Req", "HOST-53")]
    public void Comparison_ignores_hyphens_and_letter_case()
    {
        var code = Create("ABCD-EFGH-JKMN-PQRS-TVWX");

        Assert.True(code.Matches("abcdefghjkmnpqrstvwx"));
        Assert.True(code.Matches("ABCD-EFGH-JKMN-PQRS-TVWX"));
        Assert.False(code.Matches("ABCD-EFGH-JKMN-PQRS-TVWY"));
        Assert.False(code.Matches(""));
        Assert.False(code.Matches(null));
    }

    [Fact]
    [Trait("Req", "HOST-57")]
    public void No_code_works_after_setup_succeeded()
    {
        var code = Create("ABCD-EFGH-JKMN-PQRS-TVWX");

        code.Discard();

        Assert.False(code.Matches("ABCD-EFGH-JKMN-PQRS-TVWX"));
    }

    [Fact]
    [Trait("Req", "HOST-52")]
    public void Without_configuration_nothing_matches_until_a_code_is_issued()
    {
        var code = Create(null);

        Assert.False(code.IsConfigured);
        Assert.False(code.Matches(""));
    }

    private static SetupCode Create(string? configured) =>
        new(
            Options.Create(new SetupOptions { Code = configured }),
            Options.Create(new TenureOptions()),
            NullLogger<SetupCode>.Instance
        );
}

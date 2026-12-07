using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Tests.Architecture;

/// <summary>The text cleaning of 02-rules/cross-cutting.md X-80.</summary>
[Trait("Kind", "Unit")]
public sealed class TextInputTests
{
    [Theory]
    [Trait("Req", "X-80")]
    [InlineData("  Research ", "Research")]
    [InlineData("Re\u0000search", "Research")]
    [InlineData("one\r\ntwo\rthree\nfour", "one\ntwo\nthree\nfour")]
    [InlineData("a\tb", "a\tb")]
    [InlineData("a\u0007\u001b\u007f\u0085b", "ab")]
    [InlineData("\r\n  line \r\n", "line")]
    [InlineData("\u0000 \t\r\n", "")]
    [InlineData("Zoë Ångström — 日本", "Zoë Ångström — 日本")]
    public void Text_is_cleaned(string input, string expected)
    {
        Assert.Equal(expected, TextInput.Clean(input));
    }

    [Fact]
    [Trait("Req", "X-80")]
    public void A_missing_text_stays_missing()
    {
        Assert.Null(TextInput.Clean(null));
    }
}

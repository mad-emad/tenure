using System.Globalization;
using System.Text.RegularExpressions;

namespace Tenure.Api.Common.Endpoints;

/// <summary>
/// Mentions inside plain text (02-rules/cross-cutting.md X-81, X-83): the API stores a mention as
/// <c>@[&lt;employeeId&gt;]</c>. The one parser for every module that stores mentions.
/// </summary>
public static partial class Mentions
{
    /// <summary>The distinct ids of the mention tokens in a text, in order of first appearance.</summary>
    public static IReadOnlyList<Guid> IdsIn(string text) =>
        [
            .. MentionToken()
                .Matches(text)
                .Select(m => Guid.Parse(m.Groups["id"].Value, CultureInfo.InvariantCulture))
                .Distinct(),
        ];

    [GeneratedRegex(
        @"@\[(?<id>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\]",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex MentionToken();
}

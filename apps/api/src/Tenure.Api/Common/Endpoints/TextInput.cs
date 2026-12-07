using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Tenure.Api.Common.Endpoints;

/// <summary>
/// The one text cleaning of 02-rules/cross-cutting.md X-80: line ends become <c>\n</c>, every other
/// control character except tab is removed, then both ends are trimmed. A request record applies
/// it in the <c>init</c> accessor of every text property, so validation sees the cleaned value and
/// <c>[Required]</c> refuses a text that is empty once cleaned as missing:
/// <c>public required string Name { get; init => field = TextInput.Clean(value); }</c>.
/// Passwords are secrets, not text, and are never cleaned.
/// </summary>
public static class TextInput
{
    [return: NotNullIfNotNull(nameof(value))]
    public static string? Clean(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var builder = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c == '\r')
            {
                // \r\n and a lone \r are both one line end.
                builder.Append('\n');
                if (i + 1 < value.Length && value[i + 1] == '\n')
                {
                    i++;
                }
            }
            else if (c is '\n' or '\t' || !char.IsControl(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Trim();
    }
}

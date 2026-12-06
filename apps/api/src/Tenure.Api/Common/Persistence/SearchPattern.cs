using System.Text;

namespace Tenure.Api.Common.Persistence;

/// <summary>LIKE patterns built from a person's input (05-architecture.md API-35).</summary>
public static class SearchPattern
{
    /// <summary>The escape character used in every pattern.</summary>
    public const string Escape = "\\";

    /// <summary>A "contains" pattern in which <c>%</c>, <c>_</c> and <c>\</c> match themselves.</summary>
    public static string Contains(string text)
    {
        var builder = new StringBuilder(text.Length + 2).Append('%');
        foreach (var c in text)
        {
            if (c is '%' or '_' or '\\')
            {
                builder.Append('\\');
            }

            builder.Append(c);
        }

        return builder.Append('%').ToString();
    }
}

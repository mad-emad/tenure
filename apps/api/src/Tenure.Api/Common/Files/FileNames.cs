using System.Text;

namespace Tenure.Api.Common.Files;

/// <summary>Cleans an original file name to metadata (04-security.md SEC-51).</summary>
public static class FileNames
{
    public static string Clean(string? name)
    {
        var builder = new StringBuilder();
        foreach (var c in Path.GetFileName((name ?? "").Replace('\\', '/')))
        {
            if (!char.IsControl(c) && c is not '/' and not '\\' and not '"')
            {
                builder.Append(c);
            }
        }

        var cleaned = builder.ToString().Trim();
        if (cleaned.Length == 0)
        {
            cleaned = "file";
        }

        return cleaned.Length > StoredFile.FileNameMaxLength
            ? cleaned[..StoredFile.FileNameMaxLength]
            : cleaned;
    }
}

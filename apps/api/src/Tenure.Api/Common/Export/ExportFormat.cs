namespace Tenure.Api.Common.Export;

/// <summary>
/// The <c>format</c> of an export, <c>csv</c> or <c>xlsx</c> (05-architecture.md API-64): camelCase
/// on the wire, as every enum is (API-61). It is a value rather than an enum because minimal APIs
/// bind an enum from the query only by its C# name, case-sensitively, and accept a number too.
/// </summary>
public readonly record struct ExportFormat
{
    public static readonly ExportFormat Csv = new("csv");
    public static readonly ExportFormat Xlsx = new("xlsx");

    /// <summary>Every format, in the order the contract lists them.</summary>
    public static readonly IReadOnlyList<ExportFormat> All = [Csv, Xlsx];

    private readonly string? _value;

    private ExportFormat(string value) => _value = value;

    /// <summary>The wire value; empty for <c>default</c>, which no request can bind.</summary>
    public string Value => _value ?? "";

    /// <summary>Binds <c>?format=</c>: a format's name in any case; anything else answers 400.</summary>
    public static bool TryParse(string? value, out ExportFormat format)
    {
        foreach (var candidate in All)
        {
            if (string.Equals(candidate.Value, value, StringComparison.OrdinalIgnoreCase))
            {
                format = candidate;
                return true;
            }
        }

        format = default;
        return false;
    }

    public override string ToString() => Value;
}

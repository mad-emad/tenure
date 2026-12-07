using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Common.Export;

/// <summary>
/// The CSV and Excel writers (04-security.md SEC-56, 02-rules/cross-cutting.md X-52 to X-54): at
/// most 10,000 rows; calendar dates as <c>YYYY-MM-DD</c>, instants as the organization-local
/// <c>YYYY-MM-DD HH:mm</c>, amounts (<see cref="decimal"/>) as plain numbers with two decimals, enum
/// values as their member name in sentence case; a
/// text cell that a spreadsheet would read as a formula is written with a leading apostrophe,
/// numbers never are. In Excel, numbers are numeric cells, dates are date cells and everything
/// else is text, never a formula.
/// </summary>
public static class Exporter
{
    public const int MaxRows = 10_000;

    private static readonly char[] FormulaStarts = ['=', '+', '-', '@', '\t', '\r'];

    /// <summary>422 <c>common.export_too_large</c> when more rows match than an export may carry.</summary>
    public static void EnsureFits(int total)
    {
        if (total > MaxRows)
        {
            throw new DomainException(CommonErrors.ExportTooLarge);
        }
    }

    public static FileContentHttpResult Write<T>(
        IReadOnlyList<T> rows,
        IReadOnlyList<ExportColumn<T>> columns,
        ExportFormat format,
        string fileName,
        TimeZoneInfo zone
    )
    {
        EnsureFits(rows.Count);
        return format == ExportFormat.Xlsx
            ? TypedResults.File(
                Xlsx(rows, columns, zone),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName + ".xlsx"
            )
            : TypedResults.File(
                Csv(rows, columns, zone),
                "text/csv; charset=utf-8",
                fileName + ".csv"
            );
    }

    public static byte[] Csv<T>(
        IReadOnlyList<T> rows,
        IReadOnlyList<ExportColumn<T>> columns,
        TimeZoneInfo zone
    )
    {
        var text = new StringBuilder();
        text.AppendJoin(',', columns.Select(c => CsvCell(c.Header))).Append("\r\n");
        foreach (var row in rows)
        {
            text.AppendJoin(',', columns.Select(c => CsvValue(c.Value(row), zone))).Append("\r\n");
        }

        // A byte-order mark lets spreadsheet programs read UTF-8 names correctly.
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    public static byte[] Xlsx<T>(
        IReadOnlyList<T> rows,
        IReadOnlyList<ExportColumn<T>> columns,
        TimeZoneInfo zone
    )
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Export");
        for (var c = 0; c < columns.Count; c++)
        {
            sheet.Cell(1, c + 1).SetValue(columns[c].Header);
        }

        for (var r = 0; r < rows.Count; r++)
        {
            for (var c = 0; c < columns.Count; c++)
            {
                var cell = sheet.Cell(r + 2, c + 1);
                switch (columns[c].Value(rows[r]))
                {
                    case null:
                        break;
                    case decimal amount:
                        cell.SetValue(amount);
                        cell.Style.NumberFormat.Format = "0.00";
                        break;
                    case var number when number is int or long or double:
                        cell.SetValue(Convert.ToDecimal(number, CultureInfo.InvariantCulture));
                        break;
                    case DateOnly date:
                        cell.SetValue(date.ToDateTime(TimeOnly.MinValue));
                        cell.Style.DateFormat.Format = "yyyy-mm-dd";
                        break;
                    case var value:
                        // SetValue with a string stores text; a leading "=" is never a formula.
                        cell.SetValue(Neutralize(Format(value, zone)));
                        break;
                }
            }
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>A leading apostrophe on text that begins like a formula (SEC-56).</summary>
    public static string Neutralize(string text) =>
        text.Length > 0 && FormulaStarts.Contains(text[0]) ? "'" + text : text;

    private static string Format(object? value, TimeZoneInfo zone) =>
        value switch
        {
            null => "",
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTimeOffset instant => TimeZoneInfo
                .ConvertTime(instant, zone)
                .ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            decimal amount => amount.ToString("F2", CultureInfo.InvariantCulture),
            Enum e => EnumLabel(e),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? "",
        };

    /// <summary>
    /// An enum value as its member name in sentence case, words split at each capital: <c>PaidOut</c>
    /// is written "Paid out" (X-52, D76).
    /// </summary>
    public static string EnumLabel(Enum value)
    {
        var name = value.ToString();
        var label = new StringBuilder(name.Length + 4);
        foreach (var c in name)
        {
            if (char.IsUpper(c) && label.Length > 0)
            {
                label.Append(' ').Append(char.ToLowerInvariant(c));
            }
            else
            {
                label.Append(c);
            }
        }

        return label.ToString();
    }

    // Numbers are written as numbers; only text can be read as a formula.
    private static string CsvValue(object? value, TimeZoneInfo zone) =>
        value is int or long or decimal or double
            ? Format(value, zone)
            : CsvCell(Format(value, zone));

    private static string CsvCell(string text)
    {
        var safe = Neutralize(text);
        return safe.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? "\"" + safe.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : safe;
    }
}

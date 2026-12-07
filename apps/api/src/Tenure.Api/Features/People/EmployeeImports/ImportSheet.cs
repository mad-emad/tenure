using System.Globalization;
using ClosedXML.Excel;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.People.EmployeeImports;

/// <summary>One cell as read: text (cleaned, X-80) or a date from a spreadsheet date cell.</summary>
public sealed record ImportCell(string Text, DateOnly? Date)
{
    public bool IsEmpty => Text.Length == 0 && Date is null;
}

/// <summary>One data row: its spreadsheet row number and its cells by column header.</summary>
public sealed record ImportSheetRow(int Number, IReadOnlyDictionary<string, ImportCell> Cells)
{
    public ImportCell this[string column] =>
        Cells.TryGetValue(column, out var cell) ? cell : new ImportCell("", null);
}

/// <summary>
/// Reads the first worksheet of an <c>.xlsx</c> workbook (PPL-50, PPL-52). A file that is not a
/// workbook, has an unknown column, lacks a required column, or holds more than 1,000 data rows is
/// refused as a whole with 400 on <c>file</c>. Formulas are never evaluated (SEC-55).
/// </summary>
public static class ImportSheet
{
    public const int MaxRows = 1000;

    private static readonly byte[] ZipHeader = [0x50, 0x4B, 0x03, 0x04];

    public static IReadOnlyList<ImportSheetRow> Read(Stream content)
    {
        using var buffer = new MemoryStream();
        content.CopyTo(buffer);
        if (!buffer.GetBuffer().AsSpan(0, (int)buffer.Length).StartsWith(ZipHeader))
        {
            throw new InvalidRequestException("file", "Choose an Excel workbook (.xlsx).");
        }

        buffer.Position = 0;
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(buffer);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            // Whatever ClosedXML cannot open is the same refusal for the person.
            throw new InvalidRequestException("file", "Choose an Excel workbook (.xlsx).");
        }

        using (workbook)
        {
            return ReadSheet(workbook.Worksheets.First());
        }
    }

    private static List<ImportSheetRow> ReadSheet(IXLWorksheet sheet)
    {
        var used = sheet.RangeUsed();
        if (used is null)
        {
            throw new InvalidRequestException("file", "The file has no header row.");
        }

        var headerRow = used.FirstRow().RowNumber();
        var columns = ReadHeaders(sheet, headerRow, used.LastColumn().ColumnNumber());
        var rows = new List<ImportSheetRow>();
        for (var r = headerRow + 1; r <= used.LastRow().RowNumber(); r++)
        {
            var cells = columns.ToDictionary(
                c => c.Value,
                c => CellOf(sheet.Cell(r, c.Key)),
                StringComparer.Ordinal
            );
            if (cells.Values.All(c => c.IsEmpty))
            {
                continue;
            }

            if (rows.Count == MaxRows)
            {
                throw new InvalidRequestException(
                    "file",
                    "The file has more than 1,000 rows. Split it into smaller files."
                );
            }

            rows.Add(new ImportSheetRow(r, cells));
        }

        return rows;
    }

    private static Dictionary<int, string> ReadHeaders(
        IXLWorksheet sheet,
        int headerRow,
        int lastColumn
    )
    {
        var columns = new Dictionary<int, string>();
        for (var c = 1; c <= lastColumn; c++)
        {
            var header = TextInput.Clean(TextOf(sheet.Cell(headerRow, c)));
            if (header.Length == 0)
            {
                continue;
            }

            if (!ImportColumns.All.Contains(header, StringComparer.Ordinal))
            {
                throw new InvalidRequestException("file", $"Unknown column \"{header}\".");
            }

            if (columns.ContainsValue(header))
            {
                throw new InvalidRequestException(
                    "file",
                    $"The column \"{header}\" appears twice."
                );
            }

            columns[c] = header;
        }

        var missing = ImportColumns.RequiredForNew.Where(r => !columns.ContainsValue(r)).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidRequestException("file", $"Add the required column \"{missing[0]}\".");
        }

        return columns;
    }

    private static ImportCell CellOf(IXLCell cell)
    {
        if (cell.HasFormula)
        {
            return new ImportCell(TextInput.Clean(TextOf(cell.CachedValue)), null);
        }

        var value = cell.Value;
        if (value.IsDateTime)
        {
            var date = DateOnly.FromDateTime(value.GetDateTime());
            return new ImportCell(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), date);
        }

        return new ImportCell(TextInput.Clean(TextOf(value)), null);
    }

    // SEC-55: a formula cell yields, as text, the value the file saved with it; reading Value
    // would evaluate the formula on the server.
    private static string TextOf(IXLCell cell) =>
        TextOf(cell.HasFormula ? cell.CachedValue : cell.Value);

    private static string TextOf(XLCellValue value) =>
        value.Type switch
        {
            XLDataType.Text => value.GetText(),
            XLDataType.Number => value.GetNumber().ToString(CultureInfo.InvariantCulture),
            XLDataType.Boolean => value.GetBoolean() ? "TRUE" : "FALSE",
            XLDataType.DateTime => value
                .GetDateTime()
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            XLDataType.TimeSpan => value.GetTimeSpan().ToString("c", CultureInfo.InvariantCulture),
            XLDataType.Error => "",
            _ => "",
        };
}

using System.IO.Compression;
using System.Security;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Tenure.Api.Features.People.EmployeeImports;

namespace Tenure.Api.Tests.Features.People;

/// <summary>Reading an import workbook (04-security.md SEC-55).</summary>
[Trait("Kind", "Unit")]
public sealed class ImportSheetTests
{
    private const string Formula = "\"EVALUATED_\"&(1+1)";

    [Fact]
    [Trait("Req", "SEC-55")]
    public void A_formula_cell_yields_its_cached_value_and_is_never_evaluated()
    {
        // Row 2 carries a cached value unlike the formula's result, as a workbook saved by
        // another program can; row 3 carries none, as ClosedXML saves a formula.
        using var content = WithCachedValue(WorkbookWithFormulas(), "A2", "CACHED_ONLY");

        var rows = ImportSheet.Read(content);

        Assert.Equal(
            [("CACHED_ONLY", (DateOnly?)null), ("", null)],
            rows.Select(r => (r[ImportColumns.FullName].Text, r[ImportColumns.FullName].Date))
                .ToArray()
        );
    }

    private static MemoryStream WorkbookWithFormulas()
    {
        var saved = new MemoryStream();
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("People");
        string[] headers =
        [
            ImportColumns.FullName,
            ImportColumns.WorkEmail,
            ImportColumns.Company,
            ImportColumns.JoiningDate,
            ImportColumns.Shift,
        ];
        for (var c = 0; c < headers.Length; c++)
        {
            sheet.Cell(1, c + 1).Value = headers[c];
        }

        for (var r = 2; r <= 3; r++)
        {
            sheet.Cell(r, 1).FormulaA1 = Formula;
            sheet.Cell(r, 2).Value = $"person{r}@example.test";
        }

        workbook.SaveAs(saved);
        saved.Position = 0;
        return saved;
    }

    private static MemoryStream WithCachedValue(MemoryStream package, string cell, string cached)
    {
        var patched = new MemoryStream();
        using (package)
        using (var source = new ZipArchive(package, ZipArchiveMode.Read))
        using (var target = new ZipArchive(patched, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var entry in source.Entries)
            {
                using var reader = new StreamReader(entry.Open());
                var text = reader.ReadToEnd();
                if (entry.FullName.StartsWith("xl/worksheets/", StringComparison.Ordinal))
                {
                    text = Regex.Replace(
                        text,
                        $"<x:c r=\"{cell}\"[^>]*>.*?</x:c>",
                        $"<x:c r=\"{cell}\" t=\"str\"><x:f>{SecurityElement.Escape(Formula)}</x:f><x:v>{cached}</x:v></x:c>",
                        RegexOptions.Singleline,
                        TimeSpan.FromSeconds(1)
                    );
                }

                using var writer = new StreamWriter(target.CreateEntry(entry.FullName).Open());
                writer.Write(text);
            }
        }

        patched.Position = 0;
        return patched;
    }
}

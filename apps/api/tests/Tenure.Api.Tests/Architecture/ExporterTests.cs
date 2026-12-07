using System.Text;
using ClosedXML.Excel;
using Tenure.Api.Common.Export;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The cell formats of both export formats (02-rules/cross-cutting.md X-52 to X-54, 04-security.md
/// SEC-56).
/// </summary>
[Trait("Kind", "Unit")]
public sealed class ExporterTests
{
    // UTC+4 all year, so the expected local time does not depend on daylight saving.
    private static readonly TimeZoneInfo Zone = OrgClock.Resolve("Asia/Dubai");

    private static readonly ExportColumn<Row>[] Columns =
    [
        new("Name", r => r.Name),
        new("Amount", r => r.Amount),
        new("Count", r => r.Count),
        new("Started", r => r.Started),
        new("Created", r => r.Created),
    ];

    private static readonly Row[] Rows =
    [
        new(
            "=SUM(A1)",
            -50m,
            -3,
            new DateOnly(2026, 12, 6),
            new DateTimeOffset(2026, 12, 6, 22, 5, 0, TimeSpan.Zero)
        ),
        new("Ada, \"Lovelace\"", 100m, 7, null, null),
    ];

    [Fact]
    [Trait("Req", "X-52")]
    public void Csv_writes_plain_numbers_local_instants_and_iso_dates()
    {
        var lines = CsvLines();

        Assert.Equal("Name,Amount,Count,Started,Created", lines[0]);
        Assert.Equal("'=SUM(A1),-50.00,-3,2026-12-06,2026-12-07 02:05", lines[1]);
        Assert.Equal("\"Ada, \"\"Lovelace\"\"\",100.00,7,,", lines[2]);
    }

    [Fact]
    [Trait("Req", "X-53")]
    public void Csv_is_utf8_with_a_byte_order_mark_and_crlf_line_ends()
    {
        var bytes = Exporter.Csv(Rows, Columns, Zone);

        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes[..3]);
        Assert.EndsWith("\r\n", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "X-52")]
    public void Excel_writes_amounts_as_numbers_and_dates_as_date_cells()
    {
        using var stream = new MemoryStream(Exporter.Xlsx(Rows, Columns, Zone));
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheet(1);

        var amount = sheet.Cell(2, 2);
        Assert.Equal(XLDataType.Number, amount.DataType);
        Assert.Equal(-50, amount.GetDouble());
        Assert.Equal("0.00", amount.Style.NumberFormat.Format);
        Assert.Equal(XLDataType.Number, sheet.Cell(2, 3).DataType);

        var started = sheet.Cell(2, 4);
        Assert.Equal(XLDataType.DateTime, started.DataType);
        Assert.Equal(new DateTime(2026, 12, 6), started.GetDateTime());

        var created = sheet.Cell(2, 5);
        Assert.Equal(XLDataType.Text, created.DataType);
        Assert.Equal("2026-12-07 02:05", created.GetText());
    }

    [Fact]
    [Trait("Req", "X-54")]
    public void Excel_text_that_looks_like_a_formula_stays_text()
    {
        using var stream = new MemoryStream(Exporter.Xlsx(Rows, Columns, Zone));
        using var workbook = new XLWorkbook(stream);
        var name = workbook.Worksheet(1).Cell(2, 1);

        Assert.False(name.HasFormula);
        Assert.Equal(XLDataType.Text, name.DataType);
        // Excel stores a typed leading apostrophe as the cell's quote prefix.
        Assert.True(name.Style.IncludeQuotePrefix);
        Assert.Equal("=SUM(A1)", name.GetText());
    }

    [Fact]
    [Trait("Req", "X-52")]
    public void An_enum_value_is_its_member_name_in_sentence_case()
    {
        ExportColumn<Payout>[] columns = [new("Status", p => p)];
        Payout[] rows = [Payout.PaidOut, Payout.Waiting, Payout.PartlyPaidBack];

        var text = Encoding.UTF8.GetString(Exporter.Csv(rows, columns, Zone)[3..]);
        using var stream = new MemoryStream(Exporter.Xlsx(rows, columns, Zone));
        using var workbook = new XLWorkbook(stream);

        Assert.Equal(
            ["Status", "Paid out", "Waiting", "Partly paid back", ""],
            text.Split("\r\n"),
            StringComparer.Ordinal
        );
        Assert.Equal("Paid out", workbook.Worksheet(1).Cell(2, 1).GetText());
    }

    [Theory]
    [Trait("Req", "API-61")]
    [InlineData("csv", true)]
    [InlineData("xlsx", true)]
    [InlineData("XLSX", true)]
    [InlineData(" csv", false)]
    [InlineData("0", false)]
    [InlineData("Csv,Xlsx", false)]
    [InlineData(null, false)]
    public void Only_a_format_name_parses_as_an_export_format(string? value, bool parses)
    {
        Assert.Equal(parses, ExportFormat.TryParse(value, out var format));
        Assert.Equal(parses ? value!.ToLowerInvariant() : "", format.Value);
    }

    private static string[] CsvLines()
    {
        var text = Encoding.UTF8.GetString(Exporter.Csv(Rows, Columns, Zone)[3..]);
        return text.Split("\r\n");
    }

    private enum Payout
    {
        Waiting,
        PaidOut,
        PartlyPaidBack,
    }

    private sealed record Row(
        string Name,
        decimal Amount,
        int Count,
        DateOnly? Started,
        DateTimeOffset? Created
    );
}

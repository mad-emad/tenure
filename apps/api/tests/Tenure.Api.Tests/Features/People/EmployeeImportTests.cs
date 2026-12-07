using System.Net;
using System.Net.Http.Headers;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.People.EmployeeImports;
using Tenure.Api.Tests.Support;
using OrganizationEntity = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// Importing people from a workbook (02-rules/people.md PPL-13, PPL-50 to PPL-57), with the
/// chapter's worked example: one update, one create and one row whose email is in use.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class EmployeeImportTests(TestHost host)
{
    private const string Imports = "/api/v1/employee-imports";

    private static readonly string[] Headers =
    [
        ImportColumns.EmployeeNumber,
        ImportColumns.FullName,
        ImportColumns.WorkEmail,
        ImportColumns.Company,
        ImportColumns.JobTitle,
        ImportColumns.JoiningDate,
        ImportColumns.Shift,
    ];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-51")]
    [Trait("Req", "PPL-57")]
    public async Task The_worked_example_previews_then_commits_once_the_error_is_fixed()
    {
        var (org, company, adminNumber) = await SetUpAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var kofi = $"kofi.{Guid.NewGuid():N}@example.test";
        string[][] rows =
        [
            [adminNumber, "", "", "", "Head of People", "", ""],
            ["", "Kofi Mensah", kofi, company, "", "2027-03-15", "Day shift"],
            ["EMP-0200", "Lena Weber", org.Admin.Email, company, "", "2027-03-15", "Day shift"],
        ];

        using var preview = await admin.PostAsync($"{Imports}/preview", Workbook(rows), Ct);
        using var refused = await admin.PostAsync(Imports, Workbook(rows), Ct);
        rows[2][2] = $"lena.{Guid.NewGuid():N}@example.test";
        using var committed = await admin.PostAsync(Imports, Workbook(rows), Ct);

        var plan = await preview.BodyAsync<PreviewEmployeeImport.Response>();
        Assert.Equal((1, 1, 1), (plan.ToCreate, plan.ToUpdate, plan.WithErrors));
        Assert.Equal(
            [ImportRowAction.Update, ImportRowAction.Create, ImportRowAction.Error],
            plan.Rows.Select(r => r.Action).ToArray()
        );
        Assert.Equal(
            new ImportIssue(ImportColumns.WorkEmail, "This email is already in use"),
            Assert.Single(plan.Rows[2].Errors)
        );
        // Rows are numbered as the spreadsheet shows them: the header is row 1.
        var problem = await Problems.AssertAsync(
            refused,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("row 4: Work email", out _));
        Assert.Equal(
            new CommitEmployeeImport.Response(2, 1),
            await committed.BodyAsync<CommitEmployeeImport.Response>()
        );
        await AssertCommittedAsync(org);
    }

    // After the commit: the update, the counter (PPL-13) and the audit events (PPL-57): one per
    // created or updated person, and one for the import.
    private static async Task AssertCommittedAsync(TestOrganization org)
    {
        Assert.Equal("Head of People", (await org.EmployeeAsync(org.Admin.Id)).JobTitle);
        var counter = await org.ReadAsync(db =>
            db.Set<OrganizationEntity>()
                .Where(o => o.Id == org.Id)
                .Select(o => o.NextEmployeeNumber)
                .SingleAsync(Ct)
        );
        Assert.True(counter >= 201, $"counter {counter}");
        var lena = await org.ReadAsync(db =>
            db.Set<Employee>()
                .Where(e => e.EmployeeNumber == "EMP-0200")
                .Select(e => e.Id)
                .SingleAsync(Ct)
        );
        Assert.Equal(["employee.created"], await org.ActionsAsync(lena));
        Assert.Contains(
            "employee.updated",
            await org.ActionsAsync(org.Admin.Id),
            StringComparer.Ordinal
        );
        Assert.Contains(
            "organization.imported",
            await org.ActionsAsync(org.Id),
            StringComparer.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "PPL-13")]
    public async Task A_row_without_a_number_takes_the_next_number_as_the_worked_example_shows()
    {
        var (org, company, _) = await SetUpAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        await SetCounterAsync(org, 57);
        var first = await org.AddPersonAsync(Ct);
        var blank = $"blank.{Guid.NewGuid():N}@example.test";
        string[][] rows =
        [
            NewRow("EMP-0120", company),
            NewRow("EMP-0099", company),
            NewRow("LEGACY-7", company),
            ["", "Bea Blank", blank, company, "", "2027-03-15", "Day shift"],
        ];

        using var committed = await admin.PostAsync(Imports, Workbook(rows), Ct);

        Assert.Equal(HttpStatusCode.OK, committed.StatusCode);
        Assert.Equal("EMP-0057", (await org.EmployeeAsync(first.Id)).EmployeeNumber);
        Assert.Equal(("EMP-0058", 121), (await NumberOfAsync(org, blank), await CounterAsync(org)));
    }

    [Fact]
    [Trait("Req", "PPL-13")]
    public async Task A_row_without_a_number_skips_numbers_in_use_or_in_the_file()
    {
        var (org, company, _) = await SetUpAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        await SetCounterAsync(org, 57);
        await org.AddPersonAsync(Ct);
        await org.AddPersonAsync(Ct);
        // EMP-0057 and EMP-0058 exist above the counter, as after a change of prefix.
        await SetCounterAsync(org, 57);
        var blank = $"blank.{Guid.NewGuid():N}@example.test";
        string[][] rows =
        [
            NewRow("EMP-0059", company),
            ["", "Bea Blank", blank, company, "", "2027-03-15", "Day shift"],
        ];

        using var committed = await admin.PostAsync(Imports, Workbook(rows), Ct);

        Assert.Equal(HttpStatusCode.OK, committed.StatusCode);
        Assert.Equal(("EMP-0060", 61), (await NumberOfAsync(org, blank), await CounterAsync(org)));
    }

    private static string[] NewRow(string number, string company) =>
        [
            number,
            "Ned Numbered",
            $"ned.{Guid.NewGuid():N}@example.test",
            company,
            "",
            "2027-03-15",
            "Day shift",
        ];

    // Sets the counter through the change tracker, as only a test may (it never goes down, PPL-12).
    private static Task SetCounterAsync(TestOrganization org, int next) =>
        org.WriteAsync(
            async (_, db) =>
                db.Entry(await db.Set<OrganizationEntity>().SingleAsync(o => o.Id == org.Id, Ct))
                    .Property(o => o.NextEmployeeNumber)
                    .CurrentValue = next,
            Ct
        );

    private static Task<int> CounterAsync(TestOrganization org) =>
        org.ReadAsync(db =>
            db.Set<OrganizationEntity>()
                .Where(o => o.Id == org.Id)
                .Select(o => o.NextEmployeeNumber)
                .SingleAsync(Ct)
        );

    private static Task<string> NumberOfAsync(TestOrganization org, string email) =>
        org.ReadAsync(db =>
            (
                from e in db.Set<Employee>()
                join a in db.Set<Account>() on e.Id equals a.Id
                where a.NormalizedEmail == Account.Normalize(email)
                select e.EmployeeNumber
            ).SingleAsync(Ct)
        );

    [Fact]
    [Trait("Req", "PPL-54")]
    public async Task Row_errors_cover_missing_values_unknown_names_and_duplicates()
    {
        var (org, company, _) = await SetUpAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var same = $"twin.{Guid.NewGuid():N}@example.test";
        string[][] rows =
        [
            ["", "", $"a.{Guid.NewGuid():N}@example.test", company, "", "2027-03-15", "Day shift"],
            [
                "",
                "Una Known",
                $"u.{Guid.NewGuid():N}@example.test",
                "No such company",
                "",
                "2027-03-15",
                "Night",
            ],
            ["", "Tim Twin", same, company, "", "2027-03-15", "Day shift"],
            ["", "Tom Twin", same, company, "", "not a date", "Day shift"],
        ];

        using var preview = await admin.PostAsync($"{Imports}/preview", Workbook(rows), Ct);

        var plan = await preview.BodyAsync<PreviewEmployeeImport.Response>();
        Assert.Equal(4, plan.WithErrors);
        Assert.Contains(plan.Rows[0].Errors, e =>
            string.Equals(e.Column, ImportColumns.FullName, StringComparison.Ordinal)
        );
        Assert.Contains(plan.Rows[1].Errors, e =>
            string.Equals(e.Column, ImportColumns.Company, StringComparison.Ordinal)
        );
        Assert.Contains(plan.Rows[1].Errors, e =>
            string.Equals(e.Column, ImportColumns.Shift, StringComparison.Ordinal)
        );
        Assert.Contains(plan.Rows[2].Errors, e =>
            string.Equals(e.Column, ImportColumns.WorkEmail, StringComparison.Ordinal)
        );
        Assert.Contains(plan.Rows[3].Errors, e =>
            string.Equals(e.Column, ImportColumns.WorkEmail, StringComparison.Ordinal)
        );
        Assert.Contains(plan.Rows[3].Errors, e =>
            string.Equals(e.Column, ImportColumns.JoiningDate, StringComparison.Ordinal)
        );
    }

    [Fact]
    [Trait("Req", "PPL-55")]
    public async Task An_update_ignores_the_shift_column_with_a_warning()
    {
        var (org, company, adminNumber) = await SetUpAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        string[][] rows =
        [
            [adminNumber, "", "", company, "", "", "Day shift"],
        ];

        using var preview = await admin.PostAsync($"{Imports}/preview", Workbook(rows), Ct);

        var row = Assert.Single((await preview.BodyAsync<PreviewEmployeeImport.Response>()).Rows);
        Assert.Equal(ImportRowAction.Update, row.Action);
        Assert.Equal(ImportColumns.Shift, Assert.Single(row.Warnings).Column);
    }

    [Fact]
    [Trait("Req", "PPL-52")]
    public async Task An_unknown_column_fails_the_whole_file()
    {
        var (org, _, _) = await SetUpAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsync(
            $"{Imports}/preview",
            Workbook(
                [
                    ["x"],
                ],
                [.. Headers, "Salary"]
            ),
            Ct
        );

        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Fact]
    [Trait("Req", "PPL-50")]
    public async Task The_template_lists_every_column()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.GetAsync($"{Imports}/template", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync(Ct));
        var sheet = workbook.Worksheets.First();
        Assert.Equal(
            ImportColumns.All,
            sheet.Row(1).CellsUsed().Select(c => c.GetString()).ToArray()
        );
        Assert.False(sheet.Row(2).IsEmpty());
    }

    [Fact]
    [Trait("Req", "DEMO-43")]
    public async Task A_demo_organization_refuses_an_uploaded_file()
    {
        var (org, company, _) = await SetUpAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        await org.MakeDemoAsync(org.Admin.Id, Guid.NewGuid(), Guid.NewGuid(), Ct);

        using var response = await admin.PostAsync(
            $"{Imports}/preview",
            Workbook([
                ["", "Ann", "ann@example.test", company, "", "2027-03-15", "Day shift"],
            ]),
            Ct
        );

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "demo.uploads_disabled");
    }

    private async Task<(TestOrganization Org, string Company, string AdminNumber)> SetUpAsync()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddShiftAsync(Ct);
        var company = await org.ReadAsync(db =>
            db.Set<Company>().Where(c => c.Id == org.CompanyId).Select(c => c.Name).SingleAsync(Ct)
        );
        var number = (await org.EmployeeAsync(org.Admin.Id)).EmployeeNumber;
        return (org, company, number);
    }

    internal static MultipartFormDataContent Workbook(string[][] rows, string[]? headers = null)
    {
        var file = new ByteArrayContent(WorkbookBytes(rows, headers));
        file.Headers.ContentType = new MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        );
        return new MultipartFormDataContent { { file, "file", "people.xlsx" } };
    }

    internal static byte[] WorkbookBytes(string[][] rows, string[]? headers = null)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("People");
        headers ??= Headers;
        for (var c = 0; c < headers.Length; c++)
        {
            sheet.Cell(1, c + 1).Value = headers[c];
        }

        for (var r = 0; r < rows.Length; r++)
        {
            for (var c = 0; c < rows[r].Length; c++)
            {
                sheet.Cell(r + 2, c + 1).Value = rows[r][c];
            }
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}

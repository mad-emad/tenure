using System.Net;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Compensation.Loans;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>
/// Filing, editing, withdrawing, reading, listing and exporting loans
/// (LOAN-10, LOAN-11, LOAN-20 to LOAN-22, PPL-83, ACT-05, X-50 to X-55).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class LoansEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "LOAN-10")]
    public async Task Employee_requests_edits_and_withdraws_waiting_loan_and_amount_is_redacted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var typeId = await org.AddLoanTypeAsync("Salary advance", ct: Ct);
        var otherType = await org.AddLoanTypeAsync("Personal loan", ct: Ct);
        using var staff = await AuthedClient.ForAsync(sam, Ct);

        using var created = await staff.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = typeId,
                amount = 1_200m,
                reason = "Moving costs",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var loan = await created.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal(
            (LoanStatus.Waiting, true, true, false),
            (loan!.Status, loan.Can.Edit, loan.Can.Withdraw, loan.Can.Approve)
        );

        // LOAN-22: every eligible Admin is notified.
        var note = Assert.Single(
            await org.ReadAsync(db =>
                db.Set<Notification>().Where(n => n.EntityId == loan.Id).ToListAsync(Ct)
            )
        );
        Assert.Equal((org.Admin.Id, NotificationKind.LoanSubmitted), (note.RecipientId, note.Type));

        // LOAN-11 & ACT-05: editing updates fields and omits amount values in audit.
        await staff.PutAsJsonAsync(
            $"/api/v1/loans/{loan.Id}",
            new
            {
                loanTypeId = otherType,
                amount = 1_500m,
                reason = "Updated reason",
            },
            Ct
        );
        await AssertEditRedactedAndWithdrawAsync(org, staff, loan.Id);
    }

    [Fact]
    [Trait("Req", "LOAN-02")]
    public async Task Inactive_type_and_bad_decimals_are_validation_errors()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var inactive = await org.AddLoanTypeAsync("Old type", isActive: false, ct: Ct);
        var active = await org.AddLoanTypeAsync("Active", ct: Ct);
        using var staff = await AuthedClient.ForAsync(sam, Ct);

        using var off = await staff.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = inactive,
                amount = 100m,
                reason = "Need cash",
            },
            Ct
        );
        await Problems.AssertAsync(off, HttpStatusCode.BadRequest, "common.validation_failed");

        using var decimals = await staff.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = active,
                amount = 100.123m,
                reason = "Need cash",
            },
            Ct
        );
        await Problems.AssertAsync(decimals, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Fact]
    [Trait("Req", "LOAN-20")]
    public async Task Manager_cannot_read_reports_loan_and_admins_see_leaving_date_on_waiting()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddPersonAsync(Ct, "Morgan Manager");
        var report = await org.AddPersonAsync(Ct, "Riley Report", manager: manager);
        var endDate = org.Today.AddDays(5);
        await org.EndEmploymentAsync(report, endDate, Ct);
        var typeId = await org.AddLoanTypeAsync("Personal loan", ct: Ct);
        using var reportClient = await AuthedClient.ForAsync(report, Ct);
        using var managerClient = await AuthedClient.ForAsync(manager, Ct);
        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await reportClient.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = typeId,
                amount = 800m,
                reason = "Rent",
            },
            Ct
        );
        var loan = await created.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );

        await Problems.AssertAsync(
            await managerClient.GetAsync($"/api/v1/loans/{loan!.Id}", Ct),
            HttpStatusCode.Forbidden,
            "common.forbidden"
        );

        Assert.Null(loan.EmploymentEndsOn);
        var adminView = await adminClient.GetFromJsonAsync<LoanResponse>(
            $"/api/v1/loans/{loan.Id}",
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal(endDate, adminView!.EmploymentEndsOn);

        var list = await adminClient.GetFromJsonAsync<PagedResponse<LoanList.Item>>(
            $"/api/v1/loans?status=waiting&loanTypeId={typeId}&employeeId={report.Id}&q=Riley&sort=amount",
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal(endDate, Assert.Single(list!.Items).EmploymentEndsOn);
    }

    [Fact]
    [Trait("Req", "LOAN-21")]
    public async Task Export_writes_csv_and_xlsx_with_required_columns_and_audit()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "=Formula Sam");
        var typeId = await org.AddLoanTypeAsync("Salary advance", ct: Ct);
        using var staff = await AuthedClient.ForAsync(sam, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await staff.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = typeId,
                amount = 1_234.50m,
                reason = "Help",
            },
            Ct
        );
        var loan = await created.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        await admin.PostAsJsonAsync($"/api/v1/loans/{loan!.Id}/approve", new { }, Ct);
        await admin.PostAsync($"/api/v1/loans/{loan.Id}/mark-paid-out", null, Ct);

        using var csvResponse = await admin.GetAsync("/api/v1/loans/export?format=csv", Ct);
        Assert.Equal(HttpStatusCode.OK, csvResponse.StatusCode);
        var csv = Encoding
            .UTF8.GetString(await csvResponse.Content.ReadAsByteArrayAsync(Ct))
            .TrimStart('\uFEFF');
        Assert.Contains(
            "Employee,Employee number,Loan type,Amount,Status,Submitted on,Decided on,Paid out on,Completed on",
            csv,
            StringComparison.Ordinal
        );
        Assert.Contains("'=Formula Sam", csv, StringComparison.Ordinal);
        Assert.Contains("1234.50,Paid out,", csv, StringComparison.Ordinal);

        using var xlsxResponse = await admin.GetAsync("/api/v1/loans/export?format=xlsx", Ct);
        await using var stream = await xlsxResponse.Content.ReadAsStreamAsync(Ct);
        using var book = new XLWorkbook(stream);
        var sheet = book.Worksheet("Export");
        var nameCell = sheet.Cell(2, 1);
        Assert.False(nameCell.HasFormula);
        Assert.True(nameCell.Style.IncludeQuotePrefix);
        Assert.Equal("=Formula Sam", nameCell.GetString());
        Assert.Equal(1_234.50, sheet.Cell(2, 4).GetDouble(), 2);
        Assert.Equal("Paid out", sheet.Cell(2, 5).GetString());

        Assert.Equal(
            2,
            await org.ReadAsync(db =>
                db.Set<AuditEvent>().CountAsync(e => e.Action == "organization.exported", Ct)
            )
        );
    }

    private static async Task AssertEditRedactedAndWithdrawAsync(
        TestOrganization org,
        HttpClient staff,
        Guid loanId
    )
    {
        var editAudit = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .SingleAsync(e => e.EntityId == loanId && e.Action == "loan.updated", Ct)
        );
        Assert.Contains("\"amount\"", editAudit.Changes, StringComparison.Ordinal);
        Assert.DoesNotContain("1200", editAudit.Changes, StringComparison.Ordinal);
        Assert.DoesNotContain("1500", editAudit.Changes, StringComparison.Ordinal);

        using var withdrawn = await staff.PostAsync($"/api/v1/loans/{loanId}/withdraw", null, Ct);
        Assert.Equal(HttpStatusCode.NoContent, withdrawn.StatusCode);
        Assert.False(await org.ReadAsync(db => db.Set<Loan>().AnyAsync(l => l.Id == loanId, Ct)));
        Assert.True(
            await org.ReadAsync(db =>
                db.Set<AuditEvent>()
                    .AnyAsync(e => e.EntityId == loanId && e.Action == "loan.withdrawn", Ct)
            )
        );
    }
}

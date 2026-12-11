using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Exits.Requests;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Exits;

[Trait("Kind", "Integration")]
public sealed class ExitDecisionsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "EXIT-11")]
    [Trait("Req", "EXIT-20")]
    [Trait("Req", "EXIT-23")]
    [Trait("Req", "EXIT-24")]
    [Trait("Req", "EXIT-32")]
    public async Task Approval_ends_employment_deletes_future_shifts_shows_open_items_and_tabs()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var leaver = await org.AddPersonAsync(Ct, "Ethan Leaving");
        var report = await org.AddPersonAsync(Ct, "Report Person", manager: leaver);
        await SeedRecoveryItemsAsync(org, leaver.Id, org.Today.AddDays(5));

        using var employee = await AuthedClient.ForAsync(leaver, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var exit = await ExitsTestData.FileResignationAsync(employee, org.Today.AddDays(5), Ct);

        await AssertOpenItemsWithoutLoanAmountAsync(admin, exit.Id, report.Id);
        await ApproveAndVerifyEmploymentEffectsAsync(org, admin, leaver.Id, exit.Id);
        await AssertTerminalWithdrawAndCountsAsync(org, admin, employee, exit.Id);
    }

    [Fact]
    [Trait("Req", "EXIT-11")]
    [Trait("Req", "EXIT-12")]
    public async Task Past_last_day_returns_422_until_edited_and_rejection_leaves_employee_unchanged()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Nadia Staying");
        var pastExit = new ExitRequest(
            staff.Id,
            staff.Id,
            ExitKind.Resignation,
            org.Today.AddDays(-1),
            "Old date",
            false
        );
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(pastExit);
                return Task.CompletedTask;
            },
            Ct
        );

        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var pastApprove = await admin.PostAsJsonAsync(
            $"/api/v1/exits/{pastExit.Id}/approve",
            new ApproveExit.Request(),
            Ct
        );
        await Problems.AssertAsync(
            pastApprove,
            HttpStatusCode.UnprocessableEntity,
            "exits.last_day_passed"
        );

        using var rejected = await admin.PostAsJsonAsync(
            $"/api/v1/exits/{pastExit.Id}/reject",
            new RejectExit.Request { Reason = "Decided to stay." },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);

        var endDate = await org.ReadAsync(db =>
            db.Set<Employee>().Where(e => e.Id == staff.Id).Select(e => e.EndDate).SingleAsync(Ct)
        );
        Assert.Null(endDate);

        using var second = await admin.PostAsJsonAsync(
            $"/api/v1/exits/{pastExit.Id}/approve",
            new ApproveExit.Request(),
            Ct
        );
        await Problems.AssertAsync(second, HttpStatusCode.Conflict, "common.state_changed");

        using var listResp = await admin.GetAsync("/api/v1/exits?tab=rejected", Ct);
        var page = (
            await listResp.Content.ReadFromJsonAsync<PagedResponse<ListExits.Item>>(
                ExitsTestData.Json,
                Ct
            )
        )!;
        Assert.Equal([pastExit.Id], page.Items.Select(i => i.Id));
    }

    private static async Task AssertOpenItemsWithoutLoanAmountAsync(
        HttpClient admin,
        Guid exitId,
        Guid reportId
    )
    {
        using var detailResp = await admin.GetAsync($"/api/v1/exits/{exitId}", Ct);
        var rawDetail = await detailResp.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("4500", rawDetail, StringComparison.Ordinal);
        var detail = System.Text.Json.JsonSerializer.Deserialize<ExitDetailResponse>(
            rawDetail,
            ExitsTestData.Json
        )!;
        Assert.Single(detail.OpenItems!.HeldAssets);
        Assert.Single(detail.OpenItems.OpenLoans);
        Assert.Equal([reportId], detail.OpenItems.DirectReports.Select(r => r.Id));
    }

    private static async Task ApproveAndVerifyEmploymentEffectsAsync(
        TestOrganization org,
        HttpClient admin,
        Guid leaverId,
        Guid exitId
    )
    {
        using var approved = await admin.PostAsJsonAsync(
            $"/api/v1/exits/{exitId}/approve",
            new ApproveExit.Request { Note = "Approved." },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);

        var post = await org.ReadAsync(async db => new
        {
            Employee = await db.Set<Employee>().SingleAsync(e => e.Id == leaverId, Ct),
            FutureShifts = await db.Set<ShiftAssignment>()
                .CountAsync(s => s.EmployeeId == leaverId && s.StartsOn > org.Today.AddDays(5), Ct),
        });
        Assert.Equal(org.Today.AddDays(5), post.Employee.EndDate);
        Assert.Equal(EmploymentEndReason.Resigned, post.Employee.EndReason);
        Assert.Equal(0, post.FutureShifts);
    }

    private static async Task AssertTerminalWithdrawAndCountsAsync(
        TestOrganization org,
        HttpClient admin,
        HttpClient employee,
        Guid exitId
    )
    {
        var stranger = await org.AddPersonAsync(Ct, "Stranger Staff");
        using var outsider = await AuthedClient.ForAsync(stranger, Ct);
        using var outsiderWithdraw = await outsider.PostAsync(
            $"/api/v1/exits/{exitId}/withdraw",
            null,
            Ct
        );
        Assert.Equal(HttpStatusCode.Forbidden, outsiderWithdraw.StatusCode);
        using var filerWithdraw = await employee.PostAsync(
            $"/api/v1/exits/{exitId}/withdraw",
            null,
            Ct
        );
        await Problems.AssertAsync(filerWithdraw, HttpStatusCode.Conflict, "common.state_changed");

        using var countsResp = await admin.GetAsync("/api/v1/exits/counts", Ct);
        var counts = (
            await countsResp.Content.ReadFromJsonAsync<GetExitCounts.Response>(
                ExitsTestData.Json,
                Ct
            )
        )!;
        Assert.Equal(0, counts.Waiting);
        Assert.Equal(1, counts.InExitProcess);
    }

    private static Task SeedRecoveryItemsAsync(
        TestOrganization org,
        Guid leaverId,
        DateOnly lastWorkingDay
    ) =>
        org.WriteAsync(
            async (_, db) =>
            {
                var shiftId = await db.Set<Shift>().Select(s => s.Id).FirstAsync(Ct);
                db.Add(new ShiftAssignment(leaverId, shiftId, lastWorkingDay.AddDays(3), ""));

                var category = new AssetCategory("Computers", "");
                var type = new AssetType(category.Id, "Laptop 14-inch", "");
                var asset = new Asset(
                    type.Id,
                    "NSL-LAP14-999",
                    "Work Laptop",
                    org.Today.AddMonths(-6)
                );
                db.Entry(asset).Property(a => a.Status).CurrentValue = AssetStatus.Assigned;
                db.Entry(asset).Property(a => a.HolderId).CurrentValue = leaverId;

                var loanType = new LoanType("Personal", "");
                var loan = new Loan(leaverId, loanType.Id, 4500m, "Moving costs");
                loan.Approve(org.Admin.Id, org.Api.Clock.GetUtcNow(), "Ok");

                db.AddRange(category, type, asset, loanType, loan);
            },
            Ct
        );
}

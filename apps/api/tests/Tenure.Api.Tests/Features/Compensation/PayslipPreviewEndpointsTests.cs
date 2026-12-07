using System.Net;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Compensation.PayStructures;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>Payslip preview endpoints: calculation, partial month, negative net, ended and access (COMP-30 to COMP-37).</summary>
[Trait("Kind", "Integration")]
public sealed class PayslipPreviewEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "COMP-30")]
    public async Task Preview_matches_worked_example_for_self_and_holder()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(
            Ct,
            "Sam Staff",
            joiningDate: new DateOnly(org.Today.Year, org.Today.Month, 1).AddMonths(-2)
        );
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);
        await SeedWorkedExampleAsync(org, holder, sam);

        var holderView = await holder.GetFromJsonAsync<PayslipPreviewResponse>(
            $"/api/v1/pay-structures/{sam.Id}/payslip-preview",
            CompensationBuilders.Json,
            Ct
        );
        using var samClient = await AuthedClient.ForAsync(sam, Ct);
        var ownView = await samClient.GetFromJsonAsync<PayslipPreviewResponse>(
            "/api/v1/me/payslip-preview",
            CompensationBuilders.Json,
            Ct
        );

        Assert.NotNull(holderView?.Figures);
        Assert.Equal(holderView.Figures.NetPay, ownView!.Figures!.NetPay);
        Assert.Equal(
            (5_200m, 200m, 5_000m, 150m),
            (
                ownView.Figures.GrossPay,
                ownView.Figures.TotalDeductions,
                ownView.Figures.NetPay,
                ownView.Figures.TotalBenefits
            )
        );
        Assert.False(ownView.Figures.DeductionsExceedGross);
        Assert.False(ownView.Figures.PartialMonth);
        Assert.Null(ownView.EmploymentEndedOn);
    }

    [Fact]
    [Trait("Req", "COMP-33")]
    public async Task Deductions_exceeding_gross_and_partial_month_set_flags()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var midMonth = new DateOnly(org.Today.Year, org.Today.Month, 15);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff", joiningDate: midMonth);
        var deduction = await org.AddSalaryComponentAsync(
            "Garnishment",
            SalaryComponentKind.Deduction,
            ct: Ct
        );
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);

        await holder.PutAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}",
            new { basicSalary = 500m, paymentMethod = "bankTransfer" },
            Ct
        );
        await holder.PostAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}/components",
            new
            {
                salaryComponentId = deduction,
                calculation = "flat",
                amount = 700m,
            },
            Ct
        );

        var preview = await holder.GetFromJsonAsync<PayslipPreviewResponse>(
            $"/api/v1/pay-structures/{sam.Id}/payslip-preview",
            CompensationBuilders.Json,
            Ct
        );

        Assert.Equal(-200m, preview!.Figures!.NetPay);
        Assert.True(preview.Figures.DeductionsExceedGross);
        Assert.True(preview.Figures.PartialMonth);
    }

    [Fact]
    [Trait("Req", "COMP-35")]
    public async Task Person_ended_before_current_month_has_no_preview()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var firstOfMonth = new DateOnly(org.Today.Year, org.Today.Month, 1);
        var ended = await org.AddPersonAsync(
            Ct,
            "Eli Ended",
            joiningDate: firstOfMonth.AddMonths(-6)
        );
        var lastDay = firstOfMonth.AddDays(-1);
        await org.EndEmploymentAsync(ended, lastDay, Ct);
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);

        var preview = await holder.GetFromJsonAsync<PayslipPreviewResponse>(
            $"/api/v1/pay-structures/{ended.Id}/payslip-preview",
            CompensationBuilders.Json,
            Ct
        );

        Assert.Null(preview!.Figures);
        Assert.Equal(lastDay, preview.EmploymentEndedOn);
    }

    [Fact]
    [Trait("Req", "COMP-37")]
    public async Task Non_holder_cannot_read_another_persons_preview()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var plainAdmin = await org.AddPersonAsync(Ct, "Avery Admin", admin: true);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        using var client = await AuthedClient.ForAsync(plainAdmin, Ct);

        using var response = await client.GetAsync(
            $"/api/v1/pay-structures/{sam.Id}/payslip-preview",
            Ct
        );

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "common.forbidden");
    }

    private static async Task SeedWorkedExampleAsync(
        TestOrganization org,
        HttpClient holder,
        TestPerson sam
    )
    {
        var housing = await org.AddSalaryComponentAsync("Housing allowance", ct: Ct);
        var transport = await org.AddSalaryComponentAsync("Transport allowance", ct: Ct);
        var pension = await org.AddSalaryComponentAsync(
            "Pension",
            SalaryComponentKind.Deduction,
            ct: Ct
        );
        var health = await org.AddSalaryComponentAsync(
            "Health insurance",
            SalaryComponentKind.Benefit,
            ct: Ct
        );

        await holder.PutAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}",
            new { basicSalary = 4_000m, paymentMethod = "bankTransfer" },
            Ct
        );
        object[] assignments =
        [
            new
            {
                salaryComponentId = housing,
                calculation = "flat",
                amount = 800m,
            },
            new
            {
                salaryComponentId = transport,
                calculation = "percentage",
                percentage = 10m,
            },
            new
            {
                salaryComponentId = pension,
                calculation = "percentage",
                percentage = 5m,
            },
            new
            {
                salaryComponentId = health,
                calculation = "flat",
                amount = 150m,
            },
        ];
        foreach (var body in assignments)
        {
            await holder.PostAsJsonAsync($"/api/v1/pay-structures/{sam.Id}/components", body, Ct);
        }
    }
}

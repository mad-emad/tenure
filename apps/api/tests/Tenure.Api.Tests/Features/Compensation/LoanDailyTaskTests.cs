using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Compensation;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Compensation.Loans;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

[Trait("Kind", "Integration")]
public sealed class LoanDailyTaskTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "X-47")]
    public async Task Daily_task_auto_approves_orphaned_waiting_loan_idempotently()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var secondAdmin = await org.AddPersonAsync(
            Ct,
            "Avery Admin",
            admin: true,
            joiningDate: org.Today.AddDays(-10)
        );
        var typeId = await org.AddLoanTypeAsync("Personal loan", ct: Ct);
        using var admin1 = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await admin1.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = typeId,
                amount = 900m,
                reason = "Bridge",
            },
            Ct
        );
        var loan = await created.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal(LoanStatus.Waiting, loan!.Status);

        await org.EndEmploymentAsync(secondAdmin, org.Today.AddDays(-1), Ct);
        await using var scope = org.Api.Services.CreateAsyncScope();
        using var entered = scope.ServiceProvider.GetRequiredService<TenantContext>().Enter(org.Id);
        var task = scope
            .ServiceProvider.GetServices<Tenure.Api.Common.Contracts.IDailyTask>()
            .OfType<CompensationDailyTask>()
            .Single();
        await task.RunAsync(org.Id, org.Today, Ct);
        await task.RunAsync(org.Id, org.Today, Ct);

        Assert.Equal(
            1,
            await org.ReadAsync(db =>
                db.Set<AuditEvent>()
                    .CountAsync(
                        e => e.EntityId == loan.Id && e.Action == "approval.auto-approved",
                        Ct
                    )
            )
        );
    }
}

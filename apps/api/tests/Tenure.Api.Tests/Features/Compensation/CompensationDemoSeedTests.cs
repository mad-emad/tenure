using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Compensation.PayStructures;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>
/// Compensation's part of the demo story (09-demo.md §5.6, §5.7): five salary components, four
/// assignments per person matching the preview examples for Amara, Mateo and Lina, two loan types
/// and loans LN1 to LN6 in every status.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class CompensationDemoSeedTests : IAsyncLifetime
{
    private static readonly DateTimeOffset P = new(2027, 3, 10, 18, 0, 0, TimeSpan.Zero);

    private ApiFactory _api = null!;
    private AsyncServiceScope _scope;
    private IDisposable _entered = null!;
    private AppDbContext _db = null!;
    private OrgClock _clock = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = new ApiFactory(await TestDatabase.SharedAsync(), new FakeTimeProvider(P));
        _scope = _api.Services.CreateAsyncScope();
        var created = await _scope
            .ServiceProvider.GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                OrganizationProfile.Demo,
                new NewOrganization
                {
                    Name = "Northstar Labs",
                    TimeZone = TestOrganization.TimeZone,
                    Currency = "USD",
                    DemoEndsAt = P.AddHours(4),
                },
                Ct
            );
        _entered = _scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(created.OrganizationId);
        _db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _clock = _scope.ServiceProvider.GetRequiredService<OrgClock>();
    }

    public async ValueTask DisposeAsync()
    {
        _entered.Dispose();
        await _scope.DisposeAsync();
        await _api.DisposeAsync();
    }

    [Fact]
    [Trait("Req", "SEED-06")]
    public async Task Pay_components_and_demo_people_previews_match_the_story()
    {
        var components = await _db.Set<SalaryComponent>().OrderBy(c => c.Name).ToListAsync(Ct);
        Assert.Equal(
            [
                "Gym membership",
                "Health insurance",
                "Housing allowance",
                "Pension contribution",
                "Transport allowance",
            ],
            components.Select(c => c.Name).ToList()
        );

        var people = await _db.Set<Employee>()
            .ToDictionaryAsync(e => e.EmployeeNumber, StringComparer.Ordinal, Ct);
        var assignments = await _db.Set<PayStructureComponent>().ToListAsync(Ct);
        Assert.Equal(41 * 4, assignments.Count);

        // 09-demo.md §5.6 worked previews for Amara (#15), Mateo (#14) and Lina (#2).
        var amara = await PayslipPreviewResponse.LoadAsync(_db, _clock, people["NSL-1015"].Id, Ct);
        Assert.Equal((7_350m, 540m, 6_810m, 40m), Totals(amara));

        var mateo = await PayslipPreviewResponse.LoadAsync(_db, _clock, people["NSL-1014"].Id, Ct);
        Assert.Equal((11_300m, 700m, 10_600m, 40m), Totals(mateo));

        var lina = await PayslipPreviewResponse.LoadAsync(_db, _clock, people["NSL-1002"].Id, Ct);
        Assert.Equal((13_400m, 800m, 12_600m, 40m), Totals(lina));
    }

    [Fact]
    [Trait("Req", "SEED-03")]
    public async Task Two_loan_types_and_six_loans_cover_every_status_with_no_future_instants()
    {
        var types = await _db.Set<LoanType>().OrderBy(t => t.Name).ToListAsync(Ct);
        Assert.Equal(["Personal loan", "Salary advance"], types.Select(t => t.Name).ToList());

        var loans = await _db.Set<Loan>().ToListAsync(Ct);
        Assert.Equal(6, loans.Count);
        Assert.Equal(1, loans.Count(l => l.Status == LoanStatus.Waiting));
        Assert.Equal(1, loans.Count(l => l.Status == LoanStatus.Approved));
        Assert.Equal(2, loans.Count(l => l.Status == LoanStatus.PaidOut));
        Assert.Equal(1, loans.Count(l => l.Status == LoanStatus.Completed));
        Assert.Equal(1, loans.Count(l => l.Status == LoanStatus.Rejected));

        // SEED-03 and SEED-06: no future timestamps and nobody decided their own loan.
        Assert.All(loans, l =>
        {
            Assert.True(l.CreatedAt <= P);
            if (l.DecidedAt is { } decided)
            {
                Assert.True(decided <= P);
                Assert.NotEqual(l.EmployeeId, l.DecidedBy);
            }
        });
    }

    private static (decimal Gross, decimal Deductions, decimal Net, decimal Benefits) Totals(
        PayslipPreviewResponse preview
    ) =>
        (
            preview.Figures!.GrossPay,
            preview.Figures.TotalDeductions,
            preview.Figures.NetPay,
            preview.Figures.TotalBenefits
        );
}

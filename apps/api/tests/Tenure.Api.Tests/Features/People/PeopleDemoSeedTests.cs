using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;
using OrganizationEntity = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Tests.Features.People;

/// <summary>The People module's part of the demo story (09-demo.md §5.2, SEED-04, SEED-05).</summary>
[Trait("Kind", "Integration")]
public sealed class PeopleDemoSeedTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "API-41")]
    public async Task A_demo_organization_has_the_56_people_of_the_roster()
    {
        var api = await host.ApiAsync();
        await using var scope = api.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var created = await services
            .GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                OrganizationProfile.Demo,
                new NewOrganization
                {
                    Name = "Northstar Labs",
                    TimeZone = TestOrganization.TimeZone,
                    Currency = "USD",
                    DemoEndsAt = api.Clock.GetUtcNow().AddHours(4),
                },
                Ct
            );
        using var entered = services
            .GetRequiredService<TenantContext>()
            .Enter(created.OrganizationId);
        var db = services.GetRequiredService<AppDbContext>();
        var today = OrgClock.LocalDate(api.Clock.GetUtcNow(), TestOrganization.TimeZone);

        var people = await db.Set<Employee>().AsNoTracking().ToListAsync(Ct);
        var accounts = await db.Set<Account>().AsNoTracking().ToDictionaryAsync(a => a.Id, Ct);
        var organization = await db.Set<OrganizationEntity>()
            .AsNoTracking()
            .SingleAsync(o => o.Id == created.OrganizationId, Ct);

        Assert.Equal(56, people.Count);
        Assert.Equal(
            Enumerable.Range(1, 56).Select(r => PeopleRules.DemoNumber("NSL-", r)),
            people.Select(p => p.EmployeeNumber).Order(StringComparer.Ordinal),
            StringComparer.Ordinal
        );
        Assert.Equal(
            ("NSL-", 1057),
            (organization.EmployeeNumberPrefix, organization.NextEmployeeNumber)
        );
        var byNumber = people.ToDictionary(p => p.EmployeeNumber, StringComparer.Ordinal);
        Assert.Equal(byNumber["NSL-1002"].Id, organization.DemoAdminId);
        Assert.Equal(byNumber["NSL-1014"].Id, organization.DemoTeamLeadId);
        Assert.Equal(byNumber["NSL-1015"].Id, organization.DemoContributorId);
        Assert.Equal(AccountKind.Admin, accounts[byNumber["NSL-1002"].Id].Kind);
        Assert.Null(accounts[byNumber["NSL-1028"].Id].ActivatedAt);
        Assert.Equal(
            LifecycleState.Ended,
            PeopleRules.StateOf(byNumber["NSL-1052"].EndDate, true, today)
        );
        Assert.True(byNumber["NSL-1047"].EndDate > today);
        Assert.All(accounts.Values, a =>
            Assert.EndsWith("@northstarlabs.example", a.Email, StringComparison.Ordinal)
        );
        Assert.All(people, p => Assert.StartsWith("+", p.Phone, StringComparison.Ordinal));
        AssertOneTreeWithoutLoops(people);
    }

    // Every reporting line ends at the chief executive, with no loop (ORG-31).
    private static void AssertOneTreeWithoutLoops(List<Employee> people)
    {
        var managerOf = people.ToDictionary(p => p.Id, p => p.ReportingManagerId);
        Assert.Single(people, p => p.ReportingManagerId is null);
        foreach (var person in people)
        {
            var steps = 0;
            for (var at = person.ReportingManagerId; at is { } id; at = managerOf[id])
            {
                Assert.True(++steps <= people.Count, $"{person.Name} is in a loop");
            }
        }
    }
}

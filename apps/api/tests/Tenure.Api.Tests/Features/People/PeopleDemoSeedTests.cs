using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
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
    public async Task A_demo_organization_has_the_41_people_of_the_roster()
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
        var comments = await db.Set<Comment>().AsNoTracking().ToListAsync(Ct);

        Assert.Equal(41, people.Count);
        Assert.Equal(
            RosterNumbers.Select(r => PeopleRules.DemoNumber("NSL-", r)),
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
        AssertTheAccess(people, accounts);
        Assert.Equal(
            LifecycleState.Ended,
            PeopleRules.StateOf(byNumber["NSL-1052"].EndDate, true, today)
        );
        var calendar = new DemoCalendar(today);
        Assert.Equal(calendar.After(5), byNumber["NSL-1047"].EndDate);
        Assert.True(calendar.IsWorkingDay(byNumber["NSL-1028"].JoiningDate));
        Assert.True(calendar.IsWorkingDay(byNumber["NSL-1052"].EndDate!.Value));
        AssertTheComments(comments, byNumber);
        Assert.All(accounts.Values, a =>
            Assert.EndsWith("@northstarlabs.example", a.Email, StringComparison.Ordinal)
        );
        Assert.All(people, p => Assert.StartsWith("+", p.Phone, StringComparison.Ordinal));
        AssertOneTreeWithoutLoops(people);
    }

    [Fact]
    [Trait("Req", "SEED-13")]
    public async Task Every_current_person_of_the_roster_has_their_own_sample_picture()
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

        var numbers = await db.Set<Employee>()
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => p.EmployeeNumber, Ct);
        var pictures = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.EmployeePicture)
            .ToListAsync(Ct);

        // 40 current people; #52 Pedro, who left, has none and shows his initials.
        Assert.Equal(40, pictures.Count);
        Assert.DoesNotContain(pictures, f =>
            string.Equals(numbers[f.OwnerId], "NSL-1052", StringComparison.Ordinal)
        );
        Assert.All(pictures, f =>
        {
            Assert.True(f.IsSample);
            Assert.Equal(FileContent.Jpeg, f.ContentType);
            // NSL-1007 has sample/person-07.jpg.
            Assert.Equal($"sample/person-{numbers[f.OwnerId][^2..]}.jpg", f.StorageKey);
        });
    }

    // 09-demo.md §5.2: the roster numbers that have a person; the others were left as gaps.
    private static readonly int[] RosterNumbers =
    [
        1,
        2,
        4,
        7,
        8,
        9,
        10,
        13,
        14,
        15,
        16,
        17,
        18,
        19,
        22,
        23,
        24,
        25,
        26,
        27,
        28,
        30,
        31,
        32,
        33,
        36,
        39,
        40,
        41,
        43,
        44,
        45,
        46,
        47,
        48,
        49,
        50,
        51,
        52,
        53,
        56,
    ];

    // One person has not activated their account yet and three have their access suspended, so
    // the lists show more than one status.
    private static void AssertTheAccess(List<Employee> people, Dictionary<Guid, Account> accounts)
    {
        Assert.Null(
            accounts[
                people.Single(p => p.EmployeeNumber.Equals("NSL-1028", StringComparison.Ordinal)).Id
            ].ActivatedAt
        );
        Assert.Equal(
            ["NSL-1030", "NSL-1036", "NSL-1056"],
            people
                .Where(p => accounts[p.Id].AccessSuspendedAt is not null)
                .Select(p => p.EmployeeNumber)
                .Order(StringComparer.Ordinal),
            StringComparer.Ordinal
        );
    }

    // 09-demo.md §5.12: two comments on #47 by #2, and one on the company INTL by #1.
    private static void AssertTheComments(
        List<Comment> comments,
        Dictionary<string, Employee> byNumber
    )
    {
        var ethan = byNumber["NSL-1047"].Id;
        Assert.Equal(
            [
                (
                    ethan,
                    byNumber["NSL-1002"].Id,
                    "Exit interview booked for the day before his last day."
                ),
                (ethan, byNumber["NSL-1002"].Id, "Laptop to be returned on the last day."),
            ],
            comments
                .Where(c => c.EmployeeId is not null)
                .Select(c => (c.EmployeeId!.Value, c.AuthorId, c.Body))
                .OrderBy(c => c.Body, StringComparer.Ordinal)
        );
        var onCompany = Assert.Single(comments, c => c.CompanyId is not null);
        Assert.Equal(
            (byNumber["NSL-1001"].Id, "Second support desk opened this month."),
            (onCompany.AuthorId, onCompany.Body)
        );
        // #52 Pedro works at INTL (§5.2).
        Assert.Equal(byNumber["NSL-1052"].CompanyId, onCompany.CompanyId);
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

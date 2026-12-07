using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>
/// Stands in for the People seed (WP-11) until it lands: a company and the roster numbers the
/// attendance story names, so Attendance's demo seeds can be tested on their own. Delete it once
/// the People seed is merged.
/// </summary>
public sealed class FakeRosterDemoSeed(AppDbContext db) : IDemoSeed
{
    /// <summary>The roster numbers created, all joined 400 days before T.</summary>
    public static readonly int[] Numbers =
    [
        2,
        8,
        10,
        14,
        15,
        22,
        29,
        40,
        43,
        46,
        47,
        48,
        50,
        51,
        53,
        54,
    ];

    /// <summary>Ended 30 days before T.</summary>
    public const int Ended = 30;

    /// <summary>Joins 5 days after T.</summary>
    public const int Future = 56;

    public int Order => 200;

    public Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var company = new Company("Northstar Labs, Inc.", "Northstar Labs, Inc.");
        db.Add(company);
        var joined = context.Today.AddDays(-400);
        foreach (var number in Numbers)
        {
            // #2 is the HR Admin, one of the three demo people.
            var id = number == 2 ? context.HrAdminId : Guid.CreateVersion7();
            db.Add(Person(id, number, company.Id, joined));
        }

        var ended = Person(Guid.CreateVersion7(), Ended, company.Id, joined);
        ended.EndEmployment(context.Today.AddDays(-30), EmploymentEndReason.Resigned);
        db.AddRange(
            ended,
            Person(Guid.CreateVersion7(), Future, company.Id, context.Today.AddDays(5))
        );
        return Task.CompletedTask;
    }

    private static Employee Person(Guid id, int number, Guid companyId, DateOnly joined) =>
        new(id, $"NSL-{1000 + number}", $"Person {number}", companyId, joined);
}

using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization;

/// <summary>
/// The Organization module's part of the demo story (09-demo.md §5.2, SEED-12): the numbering of
/// Northstar Labs, its two companies, its six departments and its About page. The companies and
/// departments are registered by key so the people seed can place people in them.
/// </summary>
public sealed class OrganizationDemoSeed(AppDbContext db) : IDemoSeed
{
    /// <summary>The roster numbers people NSL-1001 to NSL-1056; the counter continues after them.</summary>
    public const string EmployeeNumberPrefix = "NSL-";

    public const int NextEmployeeNumber = 1057;

    /// <summary>
    /// Structure comes before people (API-41). The Demo module records this value in
    /// <c>DemoSeedOrder.cs</c>.
    /// </summary>
    public int Order => Demo.DemoSeedOrder.Organization;

    /// <summary>The key, name and description of each department, in the order of 09-demo.md.</summary>
    private static readonly (string Key, string Name, string Description)[] Departments =
    [
        ("department:engineering", "Engineering", "Builds and runs the Northstar platform."),
        (
            "department:product-and-design",
            "Product and Design",
            "Decides what we build and how it looks."
        ),
        ("department:sales", "Sales", "Finds and signs new customers."),
        ("department:customer-support", "Customer Support", "Helps customers every working day."),
        (
            "department:people-and-operations",
            "People and Operations",
            "Hiring, onboarding, offices and the rest."
        ),
        ("department:finance", "Finance", "Pays the bills and keeps the books."),
    ];

    public const string HeroText =
        "Northstar Labs builds tools that help small teams ship reliable software.";

    public const string MissionText =
        "We make release day boring, so small teams can spend their energy on the work that matters. "
        + "Every tool we build should save its users more time than it takes to learn.";

    public const string ValuesText = "Ship carefully\nSay it plainly\nShare the load";

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var organization = await db.CurrentOrganization.SingleAsync(ct);
        organization.UseDemoNumbering(EmployeeNumberPrefix, NextEmployeeNumber);
        organization.ChangeAbout(HeroText, MissionText, ValuesText);

        SeedCompanies(context);
        foreach (var (key, name, description) in Departments)
        {
            var department = new Department(name, description);
            db.Add(department);
            context.Register(key, department.Id);
        }

        SeedAbout(context.Today);
    }

    // The headquarters and its subsidiary (09-demo.md §5.2); addresses are invented (SEED-05).
    private void SeedCompanies(DemoSeedContext context)
    {
        var inc = Company.Create(
            new CompanyDetails(
                "Northstar Labs, Inc.",
                "Northstar Labs, Inc.",
                "NSL-INC-2019-0417",
                null,
                context.Today.AddYears(-7),
                "Corporation",
                "Software",
                "Developer tools for small teams",
                "United States",
                "New York",
                "New York",
                "100 Example Street",
                "10001"
            )
        );
        var intl = Company.Create(
            new CompanyDetails(
                "Northstar Labs International Ltd.",
                "Northstar Labs International Limited",
                "NSL-INTL-2022-0911",
                inc.Id,
                context.Today.AddYears(-4),
                "Private limited company",
                "Software",
                "Sales and customer support outside the Americas",
                "United Kingdom",
                "England",
                "London",
                "200 Sample Road",
                "EC1A 1AA"
            )
        );
        db.AddRange(inc, intl);
        context.Register("company:inc", inc.Id);
        context.Register("company:intl", intl.Id);
    }

    // Four milestones and three board members (SEED-12), all invented.
    private void SeedAbout(DateOnly today)
    {
        db.AddRange(
            new Milestone(
                today.AddYears(-7).Year,
                "Northstar Labs is founded",
                "Three engineers start building the release checklist they always wanted."
            ),
            new Milestone(
                today.AddYears(-4).Year,
                "International office opened",
                "Northstar Labs International starts serving customers outside the Americas."
            ),
            new Milestone(
                today.AddYears(-2).Year,
                "100th customer",
                "A hundred teams now ship with Northstar every week."
            ),
            new Milestone(
                today.AddDays(-15).Year,
                "Second support desk",
                "A second support desk opens, so customers reach a person on a later shift."
            ),
            new BoardMember("Margit Halvorsen", BoardMemberRole.Chairman),
            new BoardMember("Tunde Adeyemi", BoardMemberRole.Member),
            new BoardMember("Priscilla Wong", BoardMemberRole.Member)
        );
    }
}

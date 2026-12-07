using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization;

/// <summary>
/// The Organization module's part of the demo story (09-demo.md §5.2): the six departments of
/// Northstar Labs, each registered by key so the people seed can place people in them.
/// </summary>
public sealed class OrganizationDemoSeed(AppDbContext db) : IDemoSeed
{
    /// <summary>
    /// Structure comes before people (API-41). The Demo module records this value in
    /// <c>DemoSeedOrder.cs</c>.
    /// </summary>
    public int Order => 100;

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

    public Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        foreach (var (key, name, description) in Departments)
        {
            var department = new Department(name, description);
            db.Add(department);
            context.Register(key, department.Id);
        }

        return Task.CompletedTask;
    }
}

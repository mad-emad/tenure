using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>The Organization module's part of the demo story (09-demo.md §5.2).</summary>
[Trait("Kind", "Integration")]
public sealed class OrganizationDemoSeedTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "API-41")]
    public async Task A_demo_organization_has_the_six_departments_of_the_story()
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

        var names = await services
            .GetRequiredService<AppDbContext>()
            .Set<Department>()
            .OrderBy(d => d.Name)
            .Select(d => d.Name)
            .ToListAsync(Ct);

        Assert.Equal(
            [
                "Customer Support",
                "Engineering",
                "Finance",
                "People and Operations",
                "Product and Design",
                "Sales",
            ],
            names
        );
    }
}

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
        var (services, scope, entered) = await EnterDemoAsync();
        await using var _ = scope;
        using var __ = entered;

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

    [Fact]
    [Trait("Req", "ORG-45")]
    [Trait("Req", "API-41")]
    public async Task A_demo_organization_has_two_companies_numbering_and_about_content()
    {
        var (services, scope, entered) = await EnterDemoAsync();
        await using var _ = scope;
        using var __ = entered;
        var db = services.GetRequiredService<AppDbContext>();

        var companies = await db.Set<Company>()
            .OrderBy(c => c.Name)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.ParentCompanyId,
            })
            .ToListAsync(Ct);
        var organization = await db.CurrentOrganization.SingleAsync(Ct);
        var milestones = await db.Set<Milestone>().CountAsync(Ct);
        var chairs = await db.Set<BoardMember>()
            .Where(b => b.Role == BoardMemberRole.Chairman)
            .Select(b => b.Name)
            .ToListAsync(Ct);

        Assert.Equal(
            ["Northstar Labs International Ltd.", "Northstar Labs, Inc."],
            companies.Select(c => c.Name),
            StringComparer.Ordinal
        );
        Assert.Equal(companies[1].Id, companies[0].ParentCompanyId);
        Assert.Null(companies[1].ParentCompanyId);
        Assert.Equal("NSL-", organization.EmployeeNumberPrefix);
        Assert.All(
            [organization.HeroText, organization.MissionText, organization.ValuesText],
            text => Assert.False(string.IsNullOrEmpty(text))
        );
        Assert.Equal(4, milestones);
        Assert.Equal(["Margit Halvorsen"], chairs);
    }

    // Creates a demo organization and enters it; the caller disposes the scope and the entry.
    private async Task<(IServiceProvider, AsyncServiceScope, IDisposable)> EnterDemoAsync()
    {
        var api = await host.ApiAsync();
        var scope = api.Services.CreateAsyncScope();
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
        var entered = services.GetRequiredService<TenantContext>().Enter(created.OrganizationId);
        return (services, scope, entered);
    }
}

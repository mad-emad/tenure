using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Praise;

[Trait("Kind", "Integration")]
public sealed class PraiseDemoSeedTests
{
    [Fact]
    [Trait("Req", "SEED-55")]
    public async Task Demo_provisions_thirty_praises_with_four_named_and_no_self_praise()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2027, 6, 15, 16, 0, 0, TimeSpan.Zero);
        await using var api = new ApiFactory(
            await TestDatabase.SharedAsync(),
            new FakeTimeProvider(now)
        );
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
                    DemoEndsAt = now.AddHours(4),
                },
                ct
            );
        using var tenant = services
            .GetRequiredService<TenantContext>()
            .Enter(created.OrganizationId);
        var db = services.GetRequiredService<AppDbContext>();

        var praises = await db.Set<Api.Features.Praise.Domain.Praise>().ToListAsync(ct);
        Assert.Equal(30, praises.Count);
        Assert.All(praises, p =>
        {
            Assert.NotEqual(p.GiverId, p.RecipientId);
            Assert.True(p.CreatedAt <= now);
        });

        var inactiveIds = await db.Set<Employee>()
            .Where(e => e.EmployeeNumber == "NSL-1028" || e.EmployeeNumber == "NSL-1052")
            .Select(e => e.Id)
            .ToHashSetAsync(ct);
        Assert.DoesNotContain(praises, p =>
            inactiveIds.Contains(p.GiverId) || inactiveIds.Contains(p.RecipientId)
        );

        Assert.Contains(praises, p =>
            string.Equals(
                p.Message,
                "Zero-downtime database migration. Calm, careful, done.",
                StringComparison.Ordinal
            )
        );
        Assert.Contains(praises, p =>
            string.Equals(
                p.Message,
                "The new onboarding checklist is a big step up.",
                StringComparison.Ordinal
            )
        );
    }
}

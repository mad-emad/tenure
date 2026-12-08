using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Assets;

[Trait("Kind", "Integration")]
public sealed class AssetsDemoSeedTests
{
    [Fact]
    [Trait("Req", "SEED-45")]
    public async Task Demo_provisions_70_assets_matching_the_story_counts_and_invariants()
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

        Assert.Equal(3, await db.Set<AssetCategory>().CountAsync(ct));
        Assert.Equal(8, await db.Set<AssetType>().CountAsync(ct));

        var assets = await db.Set<Asset>().ToListAsync(ct);
        Assert.Equal(70, assets.Count);
        Assert.Equal(63, assets.Count(a => a.Status == AssetStatus.Assigned));
        Assert.Equal(3, assets.Count(a => a.Status == AssetStatus.Available));
        Assert.Equal(2, assets.Count(a => a.Status == AssetStatus.UnderMaintenance));
        Assert.Equal(1, assets.Count(a => a.Status == AssetStatus.Disposed));
        Assert.Equal(1, assets.Count(a => a.Status == AssetStatus.Lost));

        await AssertDemoHoldersAndTimestampsAsync(db, assets, now, ct);
    }

    private static async Task AssertDemoHoldersAndTimestampsAsync(
        AppDbContext db,
        List<Asset> assets,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        // Every demo person holds what 09-demo.md §5.15 says (#2 Amara, #14 Mateo, #15 Lina).
        var byNumber = await db.Set<Employee>()
            .Where(e =>
                e.EmployeeNumber == "NSL-1002"
                || e.EmployeeNumber == "NSL-1014"
                || e.EmployeeNumber == "NSL-1015"
            )
            .ToDictionaryAsync(e => e.EmployeeNumber, e => e.Id, StringComparer.Ordinal, ct);
        Assert.Equal(2, assets.Count(a => a.HolderId == byNumber["NSL-1002"]));
        Assert.Equal(3, assets.Count(a => a.HolderId == byNumber["NSL-1014"]));
        Assert.Equal(2, assets.Count(a => a.HolderId == byNumber["NSL-1015"]));

        Assert.All(assets, a =>
        {
            Assert.True(a.CreatedAt <= now);
            Assert.Equal(a.Status == AssetStatus.Assigned, a.HolderId is not null);
        });
        var history = await db.Set<AssetHistoryEntry>().ToListAsync(ct);
        Assert.All(history, h => Assert.True(h.OccurredAt <= now));
        Assert.Contains(history, h =>
            h.Kind == AssetHistoryKind.Returned
            && string.Equals(h.Note, "Keyboard replacement", StringComparison.Ordinal)
        );
    }
}

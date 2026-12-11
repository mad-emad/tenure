using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Notifications;

[Trait("Kind", "Integration")]
public sealed class NotificationsDemoSeedTests
{
    [Fact]
    [Trait("Req", "SEED-60")]
    public async Task Demo_provisions_six_unread_and_four_older_read_notifications_per_demo_person()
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
        var clock = services.GetRequiredService<OrgClock>();
        var wd5 = clock.ToInstant(new DemoCalendar(clock.Today).Before(5), TimeOnly.MinValue);

        var demoNumbers = new[] { "NSL-1002", "NSL-1014", "NSL-1015" };
        var people = await db.Set<Employee>()
            .Where(e => demoNumbers.Contains(e.EmployeeNumber))
            .ToListAsync(ct);
        Assert.Equal(3, people.Count);

        foreach (var person in people)
        {
            var rows = await db.Set<Notification>()
                .Where(n => n.RecipientId == person.Id)
                .ToListAsync(ct);
            Assert.Equal(6, rows.Count(n => n.ReadAt is null));
            Assert.Equal(4, rows.Count(n => n.ReadAt is not null));
            Assert.All(rows, n =>
            {
                Assert.True(n.CreatedAt <= now);
                if (n.ReadAt is { } readAt)
                {
                    Assert.True(n.CreatedAt < wd5);
                    Assert.True(readAt <= now);
                }
            });
        }
    }
}

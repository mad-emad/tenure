using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Activity;

[Trait("Kind", "Integration")]
public sealed class ActivityDemoSeedTests
{
    [Fact]
    [Trait("Req", "SEED-62")]
    public async Task Demo_provisions_sign_in_events_grace_withdrawal_and_seeded_decisions()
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

        // SEED-61: 3 earlier sign-in events for each of the 3 demo people = 9 rows.
        var signIns = await db.Set<SignInEvent>().ToListAsync(ct);
        Assert.Equal(9, signIns.Count);
        Assert.All(signIns, s => Assert.True(s.OccurredAt <= now));

        var events = await db.Set<AuditEvent>().ToListAsync(ct);
        Assert.All(events, e => Assert.True(e.OccurredAt <= now));
        Assert.Contains(events, e =>
            string.Equals(e.ActorName, AuditEvent.SystemActorName, StringComparison.Ordinal)
            && string.Equals(e.Note, "Demo organization created", StringComparison.Ordinal)
        );
        Assert.Contains(events, e =>
            string.Equals(e.Action, "exit-request.withdrawn", StringComparison.Ordinal)
            && string.Equals(e.EntityLabel, "Grace Wanjiru", StringComparison.Ordinal)
        );
        Assert.Contains(events, e =>
            string.Equals(e.Action, "leave-request.approved", StringComparison.Ordinal)
        );
        Assert.Contains(events, e =>
            string.Equals(e.Action, "expense-request.paid", StringComparison.Ordinal)
        );
        Assert.Contains(events, e =>
            string.Equals(e.Action, "loan.paid-out", StringComparison.Ordinal)
        );
    }
}

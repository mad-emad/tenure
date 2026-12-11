using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Hiring;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

[Trait("Kind", "Integration")]
public sealed class HiringDemoSeedTests
{
    [Fact]
    [Trait("Req", "SEED-06")]
    [Trait("Req", "SEED-62")]
    public async Task Demo_provisions_five_candidates_with_expected_stages_tasks_and_timestamps()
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
        var today = services.GetRequiredService<OrgClock>().Today;

        await AssertStagesAndTimestampsAsync(db, today, now, ct);
        await AssertAuditEventsAsync(db, ct);
    }

    private static async Task AssertStagesAndTimestampsAsync(
        AppDbContext db,
        DateOnly today,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var candidates = await db.Set<Candidate>().AsNoTracking().ToListAsync(ct);
        var tasks = await db.Set<CandidateTask>().AsNoTracking().ToListAsync(ct);
        var offers = await db.Set<JobOffer>().AsNoTracking().ToListAsync(ct);

        Assert.Equal(5, candidates.Count);
        Assert.Equal(4, tasks.Count);
        Assert.Equal(4, offers.Count);

        var offersByCandidate = offers.ToDictionary(o => o.CandidateId);
        var tasksByCandidate = tasks
            .GroupBy(t => t.CandidateId)
            .ToDictionary(g => g.Key, g => g.Count());
        var stages = candidates.ToDictionary(
            c => c.Name,
            c =>
            {
                offersByCandidate.TryGetValue(c.Id, out var offer);
                return HiringRules.StageOf(
                    c.HiredEmployeeId,
                    offer?.Status,
                    offer?.ValidUntil,
                    tasksByCandidate.GetValueOrDefault(c.Id) > 0,
                    today
                );
            },
            StringComparer.Ordinal
        );

        Assert.Equal(CandidateStage.Preboarding, stages["Sebastián Herrera"]);
        Assert.Equal(CandidateStage.OfferReleased, stages["Noor Al-Sayed"]);
        Assert.Equal(CandidateStage.Hired, stages["Thandiwe Dlamini"]);
        Assert.Equal(CandidateStage.OfferAccepted, stages["Hana Kobayashi"]);
        Assert.Equal(CandidateStage.OfferExpired, stages["Matej Horvat"]);

        Assert.All(offers, offer =>
        {
            Assert.True(offer.CreatedAt <= now);
            Assert.True(offer.ReleasedAt is null || offer.CreatedAt <= offer.ReleasedAt);
            Assert.True(offer.RespondedAt is null || offer.ReleasedAt <= offer.RespondedAt);
        });
    }

    private static async Task AssertAuditEventsAsync(AppDbContext db, CancellationToken ct)
    {
        var actions = await db.Set<AuditEvent>()
            .AsNoTracking()
            .Where(e => e.EntityType == nameof(Candidate) || e.EntityType == nameof(JobOffer))
            .Select(e => e.Action)
            .ToListAsync(ct);
        Assert.Contains("candidate.hired", actions, StringComparer.Ordinal);
        Assert.Equal(
            4,
            actions.Count(a => string.Equals(a, "job-offer.released", StringComparison.Ordinal))
        );
        Assert.Equal(
            2,
            actions.Count(a => string.Equals(a, "job-offer.accepted", StringComparison.Ordinal))
        );
    }
}

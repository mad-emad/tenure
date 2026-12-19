using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Announcements;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Announcements;

[Trait("Kind", "Integration")]
public sealed class AnnouncementsDemoSeedTests
{
    [Fact]
    [Trait("Req", "SEED-06")]
    public async Task Demo_provisions_eight_announcements_with_audiences_comments_mentions_and_likes()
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

        var posts = await db.Set<Announcement>()
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);
        Assert.Equal(8, posts.Count);
        Assert.Equal(6, posts.Count(a => a.AudienceScope == AudienceScope.Everyone));
        Assert.Single(posts, a => a.AudienceScope == AudienceScope.Company);
        Assert.Single(posts, a => a.AudienceScope == AudienceScope.Department);
        Assert.All(posts, p => Assert.True(p.CreatedAt <= now && p.UpdatedBy is null));

        var comments = await db.Set<AnnouncementComment>().ToListAsync(ct);
        Assert.Equal(26, comments.Count);
        Assert.Single(comments, c => c.ParentCommentId is not null);
        Assert.All(comments, c => Assert.True(c.CreatedAt <= now));
        Assert.Equal(84, await db.Set<AnnouncementLike>().CountAsync(ct));

        await AssertAudiencesAndMentionsAsync(db, posts, ct);
    }

    private static async Task AssertAudiencesAndMentionsAsync(
        AppDbContext db,
        List<Announcement> posts,
        CancellationToken ct
    )
    {
        // Amara (#15, INC, Engineering) sees 6 posts (A1–A5, A7) and neither A6 (INTL) nor A8 (Product).
        var amara = await db.Set<Employee>().SingleAsync(e => e.EmployeeNumber == "NSL-1015", ct);
        var visibleToLina = posts.Count(p =>
            AnnouncementsRules.CanSee(
                p.AudienceScope,
                p.AudienceIds,
                p.AuthorId,
                amara.Id,
                amara.CompanyId,
                amara.DepartmentId,
                readerIsAdmin: false
            )
        );
        Assert.Equal(6, visibleToLina);

        Assert.True(
            await db.Set<AnnouncementCommentMention>().AnyAsync(m => m.EmployeeId == amara.Id, ct)
        );
        var oliver = await db.Set<Employee>().SingleAsync(e => e.EmployeeNumber == "NSL-1024", ct);
        Assert.True(
            await db.Set<AnnouncementMention>().AnyAsync(m => m.EmployeeId == oliver.Id, ct)
        );
    }
}

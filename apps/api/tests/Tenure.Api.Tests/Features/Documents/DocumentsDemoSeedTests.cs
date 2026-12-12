using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Documents.EmployeeDocuments;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Documents;

[Trait("Kind", "Integration")]
public sealed class DocumentsDemoSeedTests
{
    [Fact]
    [Trait("Req", "SEED-50")]
    [Trait("Req", "SEED-51")]
    public async Task Demo_shows_the_document_work_queues_from_the_roster()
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
        Assert.Equal(110, await db.Set<EmployeeDocument>().CountAsync(ct));
        Assert.Equal(4, await db.Set<OrganizationDocument>().CountAsync(ct));
        var expected = new Dictionary<ListEmployeeDocuments.Tab, int>
        {
            [ListEmployeeDocuments.Tab.Waiting] = 3,
            [ListEmployeeDocuments.Tab.Rejected] = 2,
            [ListEmployeeDocuments.Tab.Verified] = 105,
            [ListEmployeeDocuments.Tab.Expiring] = 2,
            [ListEmployeeDocuments.Tab.Expired] = 1,
            [ListEmployeeDocuments.Tab.Required] = 18,
        };
        foreach (var (tab, count) in expected)
        {
            var result = await ListEmployeeDocuments.Handle(
                new PagedRequest(),
                new ListEmployeeDocuments.Filter(tab, null, null, null, null),
                db,
                clock,
                ct
            );
            Assert.Equal(count, result.Value!.Total);
        }
    }
}

using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

[Trait("Kind", "Integration")]
public sealed class CandidatesEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "HIRE-01")]
    [Trait("Req", "HIRE-03")]
    [Trait("Req", "HIRE-06")]
    public async Task Admin_creates_edits_filters_sorts_and_deletes_candidates()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var (engineering, sales) = await AddDepartmentsAsync(org);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var c1 = await HiringTestData.CreateCandidateAsync(
            admin,
            Ct,
            "Zoe Park",
            "zoe@example.com",
            "Engineer",
            engineering.Id
        );
        var c2 = await HiringTestData.CreateCandidateAsync(
            admin,
            Ct,
            "Aaron Patel",
            "aaron@example.com",
            "Account Executive",
            sales.Id
        );
        Assert.Equal(CandidateStage.NotStarted, c1.Stage);

        // Start preboarding by adding a task (HIRE-04), then edit.
        await HiringTestData.CreateTaskAsync(admin, c1.Id, org.Today, org.Today.AddDays(3), Ct);
        await UpdateCandidateAsync(admin, c1.Id, engineering.Id);

        Assert.Equal(
            [c1.Id],
            (await ListAsync(admin, "?stage=preboarding")).Items.Select(i => i.Id)
        );
        Assert.Equal(
            [c2.Id],
            (await ListAsync(admin, $"?stage=notStarted&departmentId={sales.Id}")).Items.Select(i =>
                i.Id
            )
        );
        Assert.Equal(
            [c1.Id],
            (await ListAsync(admin, "?q=zoe.kim&sort=name")).Items.Select(i => i.Id)
        );
        Assert.Equal(
            [c2.Id, c1.Id],
            (await ListAsync(admin, "?sort=name")).Items.Select(i => i.Id)
        );

        await HiringTestData.CreateOfferAsync(
            admin,
            c1.Id,
            org.CompanyId,
            org.Today.AddDays(10),
            org.Today.AddDays(5),
            Ct,
            engineering.Id
        );
        await DeleteAndVerifyCascadesAsync(org, admin, c1.Id);
    }

    [Fact]
    [Trait("Req", "HIRE-03")]
    [Trait("Req", "HIRE-06")]
    public async Task Stage_filter_separates_released_and_expired_offers_in_the_query()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var active = await HiringTestData.CreateCandidateAsync(
            admin,
            Ct,
            "Active Offer",
            "active@example.com"
        );
        var activeOffer = await HiringTestData.CreateOfferAsync(
            admin,
            active.Id,
            org.CompanyId,
            org.Today.AddDays(10),
            org.Today.AddDays(3),
            Ct
        );
        using var releaseActive = await admin.PostAsync(
            $"/api/v1/job-offers/{activeOffer.Id}/release",
            null,
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, releaseActive.StatusCode);

        var expired = await HiringTestData.CreateCandidateAsync(
            admin,
            Ct,
            "Expired Offer",
            "expired@example.com"
        );
        await org.WriteAsync(
            (_, db) =>
            {
                var offer = new JobOffer(
                    expired.Id,
                    "Engineer",
                    org.CompanyId,
                    null,
                    org.Today.AddDays(5),
                    org.Today.AddDays(-1)
                );
                offer.Release(
                    org.Admin.Id,
                    org.Api.Clock.GetUtcNow().AddDays(-5),
                    org.Today.AddDays(-5)
                );
                db.Add(offer);
                return Task.CompletedTask;
            },
            Ct
        );

        var releasedList = await ListAsync(admin, "?stage=offerReleased");
        Assert.Equal([active.Id], releasedList.Items.Select(i => i.Id));

        var expiredList = await ListAsync(admin, "?stage=offerExpired");
        Assert.Equal([expired.Id], expiredList.Items.Select(i => i.Id));
        Assert.Equal(CandidateStage.OfferExpired, expiredList.Items[0].Stage);
    }

    [Fact]
    [Trait("Req", "HIRE-02")]
    [Trait("Req", "TEST-29")]
    public async Task Non_admins_cannot_read_or_manage_candidates()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Sam Staff");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var employee = await AuthedClient.ForAsync(staff, Ct);
        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);

        using var list = await employee.GetAsync("/api/v1/candidates", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        using var detail = await employee.GetAsync($"/api/v1/candidates/{candidate.Id}", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, detail.StatusCode);
    }

    private static async Task<(Department, Department)> AddDepartmentsAsync(TestOrganization org)
    {
        var engineering = new Department("Engineering", "");
        var sales = new Department("Sales", "");
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(engineering, sales);
                return Task.CompletedTask;
            },
            Ct
        );
        return (engineering, sales);
    }

    private static async Task UpdateCandidateAsync(HttpClient admin, Guid id, Guid departmentId)
    {
        using var updated = await admin.PutAsJsonAsync(
            $"/api/v1/candidates/{id}",
            new UpdateCandidate.Request
            {
                Name = "Zoe Park-Kim",
                Email = "zoe.kim@example.com",
                Phone = "+1-555-0100",
                JobTitle = "Senior Engineer",
                DepartmentId = departmentId,
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var dto = await updated.Content.ReadFromJsonAsync<CandidateResponse>(
            HiringTestData.Json,
            Ct
        );
        Assert.Equal(CandidateStage.Preboarding, dto!.Stage);
        Assert.Equal("Senior Engineer", dto.JobTitle);
    }

    private static async Task DeleteAndVerifyCascadesAsync(
        TestOrganization org,
        HttpClient admin,
        Guid candidateId
    )
    {
        using var deleted = await admin.DeleteAsync($"/api/v1/candidates/{candidateId}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var missing = await admin.GetAsync($"/api/v1/candidates/{candidateId}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var remaining = await org.ReadAsync(async db =>
            await db.Set<CandidateTask>().CountAsync(t => t.CandidateId == candidateId, Ct)
            + await db.Set<JobOffer>().CountAsync(o => o.CandidateId == candidateId, Ct)
        );
        Assert.Equal(0, remaining);
    }

    private static async Task<PagedResponse<ListCandidates.Item>> ListAsync(
        HttpClient admin,
        string query
    )
    {
        using var response = await admin.GetAsync($"/api/v1/candidates{query}", Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (
            await response.Content.ReadFromJsonAsync<PagedResponse<ListCandidates.Item>>(
                HiringTestData.Json,
                Ct
            )
        )!;
    }
}

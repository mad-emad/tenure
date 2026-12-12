using System.Net;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Hiring.Offers;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

[Trait("Kind", "Integration")]
public sealed class JobOffersEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "HIRE-20")]
    [Trait("Req", "HIRE-22")]
    [Trait("Req", "HIRE-23")]
    [Trait("Req", "HIRE-25")]
    [Trait("Req", "HIRE-26")]
    [Trait("Req", "HIRE-27")]
    public async Task Offer_lifecycle_draft_release_answer_once_and_replace_after_decline()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);
        var task = await HiringTestData.CreateTaskAsync(
            admin,
            candidate.Id,
            org.Today,
            org.Today,
            Ct
        );

        var offer = await HiringTestData.CreateOfferAsync(
            admin,
            candidate.Id,
            org.CompanyId,
            org.Today.AddDays(10),
            org.Today.AddDays(-1),
            Ct
        );
        Assert.Equal(JobOfferStatus.Draft, offer.Status);
        // HIRE-23: a validity date in the past offers editing, not a Release that is refused.
        Assert.True(offer.Can.Edit);
        Assert.False(offer.Can.Release);

        await AssertDraftGuardsAsync(org, admin, candidate.Id, offer.Id);
        await EditAndReleaseAsync(org, admin, offer.Id);
        await AssertReleasedGuardsAsync(org, admin, candidate.Id, task.Id, offer.Id);
        await DeclineAndReplaceAsync(org, admin, candidate.Id, offer.Id);
    }

    [Fact]
    [Trait("Req", "HIRE-24")]
    [Trait("Req", "HIRE-25")]
    public async Task Expired_offer_refuses_answer_with_409_expired_and_allows_only_delete()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);

        var offer = new JobOffer(
            candidate.Id,
            "Support Specialist",
            org.CompanyId,
            null,
            org.Today.AddDays(10),
            org.Today.AddDays(-1)
        );
        offer.Release(org.Admin.Id, org.Api.Clock.GetUtcNow().AddDays(-5), org.Today.AddDays(-5));
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(offer);
                return Task.CompletedTask;
            },
            Ct
        );

        using var get = await admin.GetAsync($"/api/v1/job-offers/{offer.Id}", Ct);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var dto = await get.Content.ReadFromJsonAsync<JobOfferResponse>(HiringTestData.Json, Ct);
        Assert.True(dto!.IsExpired);
        Assert.False(dto.Can.RecordAnswer);
        Assert.True(dto.Can.Delete);

        using var respond = await admin.PostAsJsonAsync(
            $"/api/v1/job-offers/{offer.Id}/respond",
            new RecordJobOfferAnswer.Request { Accepted = true },
            Ct
        );
        var problem = await Problems.AssertAsync(
            respond,
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
        Assert.Equal("expired", problem.GetProperty("currentStatus").GetString());

        using var delete = await admin.DeleteAsync($"/api/v1/job-offers/{offer.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }

    private static async Task AssertDraftGuardsAsync(
        TestOrganization org,
        HttpClient admin,
        Guid candidateId,
        Guid offerId
    )
    {
        using var duplicate = await admin.PostAsJsonAsync(
            $"/api/v1/candidates/{candidateId}/offer",
            new JobOfferInput
            {
                JobTitle = "Other",
                CompanyId = org.CompanyId,
                JoiningDate = org.Today.AddDays(10),
                ValidUntil = org.Today.AddDays(5),
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        using var draftAnswer = await admin.PostAsJsonAsync(
            $"/api/v1/job-offers/{offerId}/respond",
            new RecordJobOfferAnswer.Request { Accepted = true },
            Ct
        );
        Assert.Equal(HttpStatusCode.Conflict, draftAnswer.StatusCode);

        using var badRelease = await admin.PostAsync(
            $"/api/v1/job-offers/{offerId}/release",
            null,
            Ct
        );
        Assert.Equal(HttpStatusCode.BadRequest, badRelease.StatusCode);
    }

    private static async Task EditAndReleaseAsync(
        TestOrganization org,
        HttpClient admin,
        Guid offerId
    )
    {
        Assert.False(await EditAsync(org, admin, offerId, joining: 4, validUntil: 5));
        Assert.True(await EditAsync(org, admin, offerId, joining: 14, validUntil: 5));

        using var released = await admin.PostAsync(
            $"/api/v1/job-offers/{offerId}/release",
            null,
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, released.StatusCode);
        var dto = await released.Content.ReadFromJsonAsync<JobOfferResponse>(
            HiringTestData.Json,
            Ct
        );
        Assert.Equal(JobOfferStatus.Released, dto!.Status);
        Assert.NotNull(dto.ReleasedAt);
        Assert.False(dto.Can.Release);
    }

    // Edits the draft's dates (days from today) and returns whether it may now be released.
    private static async Task<bool> EditAsync(
        TestOrganization org,
        HttpClient admin,
        Guid offerId,
        int joining,
        int validUntil
    )
    {
        using var edited = await admin.PutAsJsonAsync(
            $"/api/v1/job-offers/{offerId}",
            new JobOfferInput
            {
                JobTitle = "Senior Backend Engineer",
                CompanyId = org.CompanyId,
                WorkType = WorkType.Contract,
                TimeType = TimeType.FullTime,
                JoiningDate = org.Today.AddDays(joining),
                ValidUntil = org.Today.AddDays(validUntil),
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var dto = await edited.Content.ReadFromJsonAsync<JobOfferResponse>(HiringTestData.Json, Ct);
        return dto!.Can.Release;
    }

    private static async Task AssertReleasedGuardsAsync(
        TestOrganization org,
        HttpClient admin,
        Guid candidateId,
        Guid taskId,
        Guid offerId
    )
    {
        using var editReleased = await admin.PutAsJsonAsync(
            $"/api/v1/job-offers/{offerId}",
            new JobOfferInput
            {
                JobTitle = "Changed",
                CompanyId = org.CompanyId,
                JoiningDate = org.Today.AddDays(14),
                ValidUntil = org.Today.AddDays(5),
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Conflict, editReleased.StatusCode);

        using var delTask = await admin.DeleteAsync(
            $"/api/v1/candidates/{candidateId}/tasks/{taskId}",
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, delTask.StatusCode);
        using var detailResp = await admin.GetAsync($"/api/v1/candidates/{candidateId}", Ct);
        var detail = await detailResp.Content.ReadFromJsonAsync<CandidateDetailResponse>(
            HiringTestData.Json,
            Ct
        );
        Assert.Equal(CandidateStage.OfferReleased, detail!.Stage);
    }

    private static async Task DeclineAndReplaceAsync(
        TestOrganization org,
        HttpClient admin,
        Guid candidateId,
        Guid offerId
    )
    {
        using var declined = await admin.PostAsJsonAsync(
            $"/api/v1/job-offers/{offerId}/respond",
            new RecordJobOfferAnswer.Request { Accepted = false, Note = "Competing offer." },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, declined.StatusCode);
        var dto = await declined.Content.ReadFromJsonAsync<JobOfferResponse>(
            HiringTestData.Json,
            Ct
        );
        Assert.Equal(JobOfferStatus.Rejected, dto!.Status);
        Assert.Equal("Competing offer.", dto.ResponseNote);

        using var flip = await admin.PostAsJsonAsync(
            $"/api/v1/job-offers/{offerId}/respond",
            new RecordJobOfferAnswer.Request { Accepted = true },
            Ct
        );
        Assert.Equal(HttpStatusCode.Conflict, flip.StatusCode);

        using var delOffer = await admin.DeleteAsync($"/api/v1/job-offers/{offerId}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, delOffer.StatusCode);
        var second = await HiringTestData.CreateOfferAsync(
            admin,
            candidateId,
            org.CompanyId,
            org.Today.AddDays(20),
            org.Today.AddDays(7),
            Ct
        );
        Assert.Equal(JobOfferStatus.Draft, second.Status);
    }
}

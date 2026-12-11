using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Hiring.Tasks;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

[Trait("Kind", "Integration")]
public sealed class CandidateTasksEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "HIRE-10")]
    [Trait("Req", "HIRE-11")]
    [Trait("Req", "HIRE-12")]
    [Trait("Req", "HIRE-13")]
    public async Task Feedback_provider_sees_only_safe_fields_and_records_feedback()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var provider = await org.AddPersonAsync(Ct, "Mateo Reviewer");
        var other = await org.AddPersonAsync(Ct, "Lina Unassigned");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var reviewer = await AuthedClient.ForAsync(provider, Ct);
        using var outsider = await AuthedClient.ForAsync(other, Ct);

        var candidate = await HiringTestData.CreateCandidateAsync(
            admin,
            Ct,
            "Sebastián Herrera",
            "secret-candidate@example.com",
            "Backend Engineer",
            phone: "+1-555-9999"
        );
        var task = await HiringTestData.CreateTaskAsync(
            admin,
            candidate.Id,
            org.Today,
            org.Today.AddDays(2),
            Ct,
            "Team interview",
            provider.Id
        );

        Assert.True(await HasAssignmentNotificationAsync(org, provider.Id, task.Id));
        await AssertFeedbackListIsSafeAsync(reviewer);
        await AssertFeedbackGuardsAsync(
            org,
            reviewer,
            outsider,
            candidate.Id,
            task.Id,
            provider.Id
        );

        using var passed = await reviewer.PostAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/tasks/{task.Id}/feedback",
            new RecordCandidateTaskFeedback.Request
            {
                Status = CandidateTaskStatus.Passed,
                Feedback = "Great architecture instincts and clear teamwork.",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, passed.StatusCode);
        var recorded = await passed.Content.ReadFromJsonAsync<RecordCandidateTaskFeedback.Response>(
            HiringTestData.Json,
            Ct
        );
        Assert.Equal(CandidateTaskStatus.Passed, recorded!.Status);
    }

    [Fact]
    [Trait("Req", "HIRE-10")]
    [Trait("Req", "HIRE-11")]
    [Trait("Req", "HIRE-13")]
    public async Task Reassigning_task_notifies_new_provider_and_rejects_ended_employee()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var ended = await org.AddPersonAsync(
            Ct,
            "Past Employee",
            joiningDate: org.Today.AddDays(-30)
        );
        var nextProvider = await org.AddPersonAsync(Ct, "Next Reviewer");
        await org.WriteAsync(
            async (_, db) =>
            {
                var person = await db.Set<Employee>().SingleAsync(e => e.Id == ended.Id, Ct);
                person.EndEmployment(org.Today.AddDays(-2), EmploymentEndReason.Resigned);
            },
            Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);

        using var endedResp = await admin.PostAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/tasks",
            new CreateCandidateTask.Request
            {
                Name = "Screen",
                StartsOn = org.Today,
                EndsOn = org.Today.AddDays(1),
                FeedbackProviderId = ended.Id,
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.BadRequest, endedResp.StatusCode);

        var task = await HiringTestData.CreateTaskAsync(
            admin,
            candidate.Id,
            org.Today,
            org.Today,
            Ct
        );
        using var updated = await admin.PutAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/tasks/{task.Id}",
            new UpdateCandidateTask.Request
            {
                Name = "Screen updated",
                StartsOn = org.Today,
                EndsOn = org.Today.AddDays(3),
                FeedbackProviderId = nextProvider.Id,
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.True(await HasAssignmentNotificationAsync(org, nextProvider.Id, task.Id));

        using var deleted = await admin.DeleteAsync(
            $"/api/v1/candidates/{candidate.Id}/tasks/{task.Id}",
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    [Trait("Req", "HIRE-05")]
    [Trait("Req", "HIRE-12")]
    public async Task Feedback_on_hired_candidate_gives_403_to_stranger_and_409_to_assigned_provider()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var provider = await org.AddPersonAsync(Ct, "Assigned Reviewer");
        var stranger = await org.AddPersonAsync(Ct, "Stranger Staff");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var reviewer = await AuthedClient.ForAsync(provider, Ct);
        using var outsider = await AuthedClient.ForAsync(stranger, Ct);

        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);
        var task = await HiringTestData.CreateTaskAsync(
            admin,
            candidate.Id,
            org.Today,
            org.Today.AddDays(2),
            Ct,
            feedbackProviderId: provider.Id
        );
        var offer = await HiringTestData.CreateOfferAsync(
            admin,
            candidate.Id,
            org.CompanyId,
            org.Today.AddDays(5),
            org.Today.AddDays(2),
            Ct
        );
        await HiringTestData.ReleaseAndAcceptAsync(admin, offer.Id, Ct);
        var shiftId = await org.DefaultShiftIdAsync(Ct);
        using var hired = await admin.PostAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/hire",
            HiringTestData.HireInput(shiftId, candidate, offer),
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, hired.StatusCode);

        var payload = new RecordCandidateTaskFeedback.Request
        {
            Status = CandidateTaskStatus.Passed,
            Feedback = "Late note",
        };
        using var strangerResp = await outsider.PostAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/tasks/{task.Id}/feedback",
            payload,
            Ct
        );
        Assert.Equal(HttpStatusCode.Forbidden, strangerResp.StatusCode);

        using var providerResp = await reviewer.PostAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/tasks/{task.Id}/feedback",
            payload,
            Ct
        );
        var problem = await Problems.AssertAsync(
            providerResp,
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
        Assert.Equal("hired", problem.GetProperty("currentStatus").GetString());
    }

    private static Task<bool> HasAssignmentNotificationAsync(
        TestOrganization org,
        Guid recipientId,
        Guid taskId
    ) =>
        org.ReadAsync(db =>
            db.Set<Notification>()
                .AnyAsync(
                    n =>
                        n.RecipientId == recipientId
                        && n.Type == NotificationKind.CandidateTaskAssigned
                        && n.EntityId == taskId,
                    Ct
                )
        );

    private static async Task AssertFeedbackListIsSafeAsync(HttpClient reviewer)
    {
        using var response = await reviewer.GetAsync("/api/v1/me/feedback-requests", Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("secret-candidate@example.com", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("+1-555-9999", raw, StringComparison.Ordinal);
        var page = JsonSerializer.Deserialize<PagedResponse<ListMyFeedbackRequests.Item>>(
            raw,
            HiringTestData.Json
        )!;
        var item = Assert.Single(page.Items);
        Assert.Equal("Sebastián Herrera", item.CandidateName);
        Assert.Equal("Backend Engineer", item.CandidateJobTitle);
    }

    private static async Task AssertFeedbackGuardsAsync(
        TestOrganization org,
        HttpClient reviewer,
        HttpClient outsider,
        Guid candidateId,
        Guid taskId,
        Guid providerId
    )
    {
        using var editAttempt = await reviewer.PutAsJsonAsync(
            $"/api/v1/candidates/{candidateId}/tasks/{taskId}",
            new UpdateCandidateTask.Request
            {
                Name = "Team interview",
                StartsOn = org.Today,
                EndsOn = org.Today.AddDays(5),
                FeedbackProviderId = providerId,
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Forbidden, editAttempt.StatusCode);

        using var outsiderFeedback = await outsider.PostAsJsonAsync(
            $"/api/v1/candidates/{candidateId}/tasks/{taskId}/feedback",
            new RecordCandidateTaskFeedback.Request
            {
                Status = CandidateTaskStatus.Passed,
                Feedback = "Trying to spoof.",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Forbidden, outsiderFeedback.StatusCode);

        using var missingText = await reviewer.PostAsJsonAsync(
            $"/api/v1/candidates/{candidateId}/tasks/{taskId}/feedback",
            new RecordCandidateTaskFeedback.Request
            {
                Status = CandidateTaskStatus.Passed,
                Feedback = "",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.BadRequest, missingText.StatusCode);
    }
}

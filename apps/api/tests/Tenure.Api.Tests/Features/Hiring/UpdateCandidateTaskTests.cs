using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Tasks;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

[Trait("Kind", "Integration")]
public sealed class UpdateCandidateTaskTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "HIRE-10")]
    [Trait("Req", "HIRE-11")]
    public async Task A_task_stays_editable_after_its_feedback_provider_leaves()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var leaver = await org.AddPersonAsync(
            Ct,
            "Rafael Leaving",
            joiningDate: org.Today.AddDays(-30)
        );
        var other = await org.AddPersonAsync(Ct, "Yara Gone", joiningDate: org.Today.AddDays(-30));
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);
        var task = await HiringTestData.CreateTaskAsync(
            admin,
            candidate.Id,
            org.Today,
            org.Today,
            Ct,
            feedbackProviderId: leaver.Id
        );
        await org.WriteAsync(
            async (_, db) =>
            {
                foreach (
                    var person in await db.Set<Employee>()
                        .Where(e => e.Id == leaver.Id || e.Id == other.Id)
                        .ToListAsync(Ct)
                )
                {
                    person.EndEmployment(org.Today.AddDays(-1), EmploymentEndReason.Resigned);
                }
            },
            Ct
        );
        var path = $"/api/v1/candidates/{candidate.Id}/tasks/{task.Id}";

        using var kept = await admin.PutAsJsonAsync(path, Edit(org, leaver.Id), Ct);
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);
        var saved = await kept.Content.ReadFromJsonAsync<CandidateTaskResponse>(
            HiringTestData.Json,
            Ct
        );
        Assert.Equal("Reference check, renamed", saved!.Name);
        Assert.Equal(leaver.Id, saved.FeedbackProvider?.Id);

        // Assigning someone whose employment has ended is still refused.
        using var assigned = await admin.PutAsJsonAsync(path, Edit(org, other.Id), Ct);
        var problem = await Problems.AssertAsync(
            assigned,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("feedbackProviderId", out _));
    }

    private static UpdateCandidateTask.Request Edit(TestOrganization org, Guid providerId) =>
        new()
        {
            Name = "Reference check, renamed",
            StartsOn = org.Today,
            EndsOn = org.Today.AddDays(1),
            FeedbackProviderId = providerId,
        };
}

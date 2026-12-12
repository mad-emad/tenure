using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Hiring.Tasks;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

/// <summary>
/// Every change to a candidate takes the candidate's row lock and re-reads it, so it waits for a
/// concurrent "Hire" and then refuses a hired candidate (HIRE-05, HIRE-44); a failed hire leaves
/// nothing behind (HIRE-43). Each test holds the lock in <see cref="HeldTransaction"/> and checks
/// the request waits on it.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class CandidateLockTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string> Changes =>
        [
            "update candidate",
            "delete candidate",
            "create task",
            "update task",
            "delete task",
            "record feedback",
        ];

    [Theory]
    [MemberData(nameof(Changes))]
    [Trait("Req", "HIRE-05")]
    [Trait("Req", "HIRE-11")]
    public async Task A_change_waiting_on_a_hire_is_refused_once_the_candidate_is_hired(
        string change
    )
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var hired = await org.AddPersonAsync(Ct, "Hired Elsewhere");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);
        var task = await HiringTestData.CreateTaskAsync(
            admin,
            candidate.Id,
            org.Today,
            org.Today,
            Ct
        );

        await using var held = await HeldTransaction.BeginAsync(org, Ct);
        await held.Locks.LockAsync<Candidate>(candidate.Id, Ct);
        var pending = SendAsync(admin, change, candidate.Id, task.Id);
        Assert.True(await held.WaitUntilBlockingAsync(Ct), $"{change} did not lock the candidate");
        (await held.Db.Set<Candidate>().SingleAsync(c => c.Id == candidate.Id, Ct)).MarkHired(
            hired.Id
        );
        await held.CommitAsync(Ct);

        using var response = await pending;
        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
        Assert.Equal("hired", problem.GetProperty("currentStatus").GetString());
        var after = await org.ReadAsync(async db => new
        {
            Candidate = await db.Set<Candidate>()
                .SingleOrDefaultAsync(c => c.Id == candidate.Id, Ct),
            Tasks = await db.Set<CandidateTask>()
                .CountAsync(t => t.CandidateId == candidate.Id, Ct),
        });
        Assert.Equal(hired.Id, after.Candidate?.HiredEmployeeId);
        Assert.Equal(candidate.Name, after.Candidate?.Name);
        Assert.Equal(1, after.Tasks);
    }

    [Fact]
    [Trait("Req", "HIRE-44")]
    public async Task A_hire_waiting_on_another_hire_finds_the_candidate_hired()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var first = await org.AddPersonAsync(Ct, "First Hire");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var (candidate, input) = await AcceptedCandidateAsync(org, admin);

        await using var held = await HeldTransaction.BeginAsync(org, Ct);
        await held.Locks.LockAsync<Candidate>(candidate.Id, Ct);
        var pending = admin.PostAsJsonAsync($"/api/v1/candidates/{candidate.Id}/hire", input, Ct);
        Assert.True(await held.WaitUntilBlockingAsync(Ct), "Hire did not lock the candidate");
        (await held.Db.Set<Candidate>().SingleAsync(c => c.Id == candidate.Id, Ct)).MarkHired(
            first.Id
        );
        await held.CommitAsync(Ct);

        using var response = await pending;
        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
        Assert.Equal("hired", problem.GetProperty("currentStatus").GetString());
        var after = await org.ReadAsync(async db => new
        {
            HiredId = await db.Set<Candidate>()
                .Where(c => c.Id == candidate.Id)
                .Select(c => c.HiredEmployeeId)
                .SingleAsync(Ct),
            SecondEmployees = await db.Set<Employee>().CountAsync(e => e.Name == input.Name, Ct),
        });
        Assert.Equal(first.Id, after.HiredId);
        Assert.Equal(0, after.SecondEmployees);
    }

    [Fact]
    [Trait("Req", "HIRE-43")]
    public async Task A_hire_that_fails_when_saving_leaves_no_employee_link_or_used_number()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var (candidate, input) = await AcceptedCandidateAsync(org, admin);
        var counterAtStart = await NextNumberAsync(org);

        // The hire passes its email check, then waits on the employee-number counter; meanwhile
        // another account takes the email, so the hire's save fails on the unique index after
        // the number was allocated and the employee added.
        await using var held = await HeldTransaction.BeginAsync(org, Ct);
        await held.Locks.LockOrganizationAsync(Ct);
        var pending = admin.PostAsJsonAsync($"/api/v1/candidates/{candidate.Id}/hire", input, Ct);
        Assert.True(await held.WaitUntilBlockingAsync(Ct), "Hire did not reach the counter");
        var number = await held.Locks.NextEmployeeNumberAsync(Ct);
        var id = Guid.CreateVersion7();
        held.Db.AddRange(
            new Employee(id, number, "Email Taker", org.CompanyId, org.Today),
            new Account(id, input.WorkEmail, AccountKind.Employee, false),
            new PayStructure(id)
        );
        await held.CommitAsync(Ct);

        using var response = await pending;
        await Problems.AssertAsync(response, HttpStatusCode.Conflict, "common.conflict");
        var after = await org.ReadAsync(async db => new
        {
            HiredId = await db.Set<Candidate>()
                .Where(c => c.Id == candidate.Id)
                .Select(c => c.HiredEmployeeId)
                .SingleAsync(Ct),
            Employees = await db.Set<Employee>().CountAsync(e => e.Name == input.Name, Ct),
        });
        Assert.Null(after.HiredId);
        Assert.Equal(0, after.Employees);
        // Only the email taker's number was used: the hire's allocation was rolled back.
        Assert.Equal(counterAtStart + 1, await NextNumberAsync(org));
    }

    private static Task<int> NextNumberAsync(TestOrganization org) =>
        org.ReadAsync(db =>
            db.CurrentOrganization.Select(o => o.NextEmployeeNumber).SingleAsync(Ct)
        );

    private static async Task<(CandidateResponse, HireCandidate.Request)> AcceptedCandidateAsync(
        TestOrganization org,
        HttpClient admin
    )
    {
        var candidate = await HiringTestData.CreateCandidateAsync(
            admin,
            Ct,
            "Imani Okafor",
            $"imani.{Guid.NewGuid():N}@example.com"
        );
        var offer = await HiringTestData.CreateOfferAsync(
            admin,
            candidate.Id,
            org.CompanyId,
            org.Today.AddDays(12),
            org.Today.AddDays(2),
            Ct
        );
        await HiringTestData.ReleaseAndAcceptAsync(admin, offer.Id, Ct);
        var shiftId = await org.DefaultShiftIdAsync(Ct);
        return (candidate, HiringTestData.HireInput(shiftId, candidate, offer));
    }

    private static Task<HttpResponseMessage> SendAsync(
        HttpClient admin,
        string change,
        Guid candidateId,
        Guid taskId
    )
    {
        var candidate = $"/api/v1/candidates/{candidateId}";
        var task = $"{candidate}/tasks/{taskId}";
        var taskInput = new CreateCandidateTask.Request
        {
            Name = "Changed task",
            StartsOn = new DateOnly(2027, 1, 4),
            EndsOn = new DateOnly(2027, 1, 5),
        };
        return change switch
        {
            "update candidate" => admin.PutAsJsonAsync(
                candidate,
                new UpdateCandidate.Request
                {
                    Name = "Changed Name",
                    Email = "changed@example.com",
                    JobTitle = "Changed",
                },
                Ct
            ),
            "delete candidate" => admin.DeleteAsync(candidate, Ct),
            "create task" => admin.PostAsJsonAsync($"{candidate}/tasks", taskInput, Ct),
            "update task" => admin.PutAsJsonAsync(task, taskInput, Ct),
            "delete task" => admin.DeleteAsync(task, Ct),
            "record feedback" => admin.PostAsJsonAsync(
                $"{task}/feedback",
                new RecordCandidateTaskFeedback.Request { Status = CandidateTaskStatus.InProgress },
                Ct
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, null),
        };
    }
}

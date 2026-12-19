using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// A change that can leave a Waiting step without a decider hands the orphaned steps over
/// (02-rules/cross-cutting.md X-47): suspending access, changing the account kind, changing the
/// reporting manager and ending employment. The request modules are replaced by a counting fake.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class WaitingStepsTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "X-47")]
    public async Task Each_change_that_can_orphan_a_step_hands_the_steps_over()
    {
        var fake = new FakeWaitingSteps();
        await using var api = new ApiFactory(
            await TestDatabase.SharedAsync(),
            configure: services => services.AddSingleton<IWaitingSteps>(fake)
        );
        var org = await TestOrganization.CreateAsync(api, Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var counts = new List<int>();
        var statuses = new List<HttpStatusCode>();
        async Task Step(Func<Task<HttpResponseMessage>> send)
        {
            using var response = await send();
            statuses.Add(response.StatusCode);
            counts.Add(fake.Calls);
        }

        await Step(() => admin.PostAsync($"{Employees}/{sam.Id}/suspend-access", null, Ct));
        await Step(() =>
            admin.PutAsJsonAsync($"{Employees}/{bo.Id}/account-kind", new { kind = "employee" }, Ct)
        );
        await Step(() => admin.PutAsJsonAsync($"{Employees}/{bo.Id}", Edit(org, "Bo Admin"), Ct));
        await Step(() => admin.PutAsJsonAsync($"{Employees}/{bo.Id}", Edit(org, "Bo Renamed"), Ct));
        await Step(() =>
            admin.PostAsJsonAsync(
                $"{Employees}/{bo.Id}/end-employment",
                new { endDate = org.Today, reason = "other" },
                Ct
            )
        );

        Assert.All(statuses, s => Assert.Equal(HttpStatusCode.NoContent, s));
        // Renaming keeps the reporting line, so it hands nothing over.
        Assert.Equal([1, 2, 3, 3, 4], counts);
    }

    private static object Edit(TestOrganization org, string name) =>
        new
        {
            name,
            companyId = org.CompanyId,
            joiningDate = org.Today,
            reportingManagerId = org.Admin.Id,
        };
}

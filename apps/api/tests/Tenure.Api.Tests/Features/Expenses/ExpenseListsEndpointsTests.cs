using System.Net;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Expenses.ExpenseRequests;
using Tenure.Api.Features.Expenses.ExpenseSummary;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

[Trait("Kind", "Integration")]
public sealed class ExpenseListsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Lists_use_the_callers_scope_and_apply_search_category_and_status()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddPersonAsync(Ct, "Casey Lead");
        var direct = await org.AddPersonAsync(Ct, "Robin Direct", manager: manager);
        var indirect = await org.AddPersonAsync(Ct, "Frankie Report", manager: direct);
        using var lead = await AuthedClient.ForAsync(manager, Ct);
        using var claimant = await AuthedClient.ForAsync(direct, Ct);
        using var other = await AuthedClient.ForAsync(indirect, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var travel = await org.AddCategoryAsync(Ct);
        var meals = await org.AddCategoryAsync(Ct, "Meals");
        var request = await ExpenseTestData.FileAsync(claimant, travel.Id, org.Today, Ct);
        var second = await ExpenseTestData.FileAsync(other, meals.Id, org.Today, Ct);

        var team = await ListAsync(lead, "/api/v1/team/expense-requests");
        Assert.Equal(request.Id, Assert.Single(team.Items).Id);
        var mine = await ListAsync(other, "/api/v1/me/expense-requests");
        Assert.Equal(second.Id, Assert.Single(mine.Items).Id);
        using var forbidden = await other.GetAsync("/api/v1/team/expense-requests", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var hidden = await lead.GetAsync($"/api/v1/expense-requests/{second.Id}", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, hidden.StatusCode);
        var filtered = await ListAsync(
            admin,
            $"/api/v1/expense-requests?categoryId={travel.Id}&status=waiting&q=Robin"
        );
        Assert.Equal(request.Id, Assert.Single(filtered.Items).Id);
        var all = await ListAsync(admin, "/api/v1/expense-requests?pageSize=1&sort=total");
        Assert.Single(all.Items);
    }

    [Fact]
    public async Task Summary_is_admin_only_and_uses_the_paid_date()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var owner = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var employee = await AuthedClient.ForAsync(owner, Ct);
        var category = await org.AddCategoryAsync(Ct);
        var paid = await ExpenseTestData.FileAsync(admin, category.Id, org.Today, Ct);
        await ExpenseTestData.FileAsync(employee, category.Id, org.Today, Ct);
        Assert.Equal(ExpenseRequestStatus.Paid, paid.Status);
        using var refused = await employee.GetAsync("/api/v1/expense-summary", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        var summary = await admin.GetFromJsonAsync<GetExpenseSummary.Response>(
            "/api/v1/expense-summary",
            ExpenseTestData.Json,
            Ct
        );
        Assert.Equal(
            (1, 25.50m, 1),
            (summary!.PaidRequests, summary.PaidAmount, summary.WaitingRequests)
        );
        Assert.Equal(12, summary.PaidPerMonth.Count);
        Assert.Equal(category.Id, Assert.Single(summary.PaidByCategory).CategoryId);
    }

    private static async Task<PagedResponse<ExpenseRequestList.Item>> ListAsync(
        HttpClient client,
        string path
    ) =>
        (
            await client.GetFromJsonAsync<PagedResponse<ExpenseRequestList.Item>>(
                path,
                ExpenseTestData.Json,
                Ct
            )
        )!;
}

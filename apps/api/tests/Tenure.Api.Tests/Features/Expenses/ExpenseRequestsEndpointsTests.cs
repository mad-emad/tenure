using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Expenses.ExpenseRequests;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

[Trait("Kind", "Integration")]
public sealed class ExpenseRequestsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Owner_can_edit_and_withdraw_a_waiting_request()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var owner = await org.AddPersonAsync(Ct);
        var category = await org.AddCategoryAsync(Ct);
        using var client = await AuthedClient.ForAsync(owner, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var request = await ExpenseTestData.FileAsync(client, category.Id, org.Today, Ct);
        var path = $"/api/v1/expense-requests/{request.Id}";
        Assert.Equal(
            (owner.Id, 25.50m, ExpenseRequestStatus.Waiting),
            (request.Employee.Id, request.Total, request.Status)
        );
        Assert.True(request.Can.Edit);
        Assert.True(request.Can.Withdraw);

        using var refused = await admin.PutAsJsonAsync(
            path,
            ExpenseTestData.Input(category.Id, org.Today),
            Ct
        );
        await Problems.AssertAsync(refused, HttpStatusCode.Forbidden, "common.forbidden");
        using var badItem = await client.PutAsJsonAsync(
            path,
            ExpenseTestData.Input(category.Id, org.Today, Guid.NewGuid()),
            Ct
        );
        await Problems.AssertAsync(badItem, HttpStatusCode.BadRequest, "common.validation_failed");

        var item = Assert.Single(request.Items);
        using var edited = await client.PutAsJsonAsync(
            path,
            ExpenseTestData.Input(category.Id, org.Today, item.Id, 51m),
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var saved = await edited.Content.ReadFromJsonAsync<ExpenseRequestResponse>(
            ExpenseTestData.Json,
            Ct
        );
        Assert.Equal(51m, saved!.Total);
        Assert.Equal(item.Id, Assert.Single(saved.Items).Id);

        using var withdrawn = await client.PostAsync($"{path}/withdraw", null, Ct);
        Assert.Equal(HttpStatusCode.NoContent, withdrawn.StatusCode);
        using var missing = await client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Theory]
    [InlineData(1, 20)]
    [InlineData(0, 0)]
    public async Task Invalid_date_or_amount_refuses_the_entire_request(int days, int amount)
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var owner = await org.AddPersonAsync(Ct);
        var category = await org.AddCategoryAsync(Ct);
        using var client = await AuthedClient.ForAsync(owner, Ct);
        using var response = await client.PostAsJsonAsync(
            "/api/v1/me/expense-requests",
            ExpenseTestData.Input(category.Id, org.Today.AddDays(days), amount: amount),
            Ct
        );
        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "common.validation_failed");
        Assert.False(await org.ReadAsync(db => db.Set<ExpenseRequest>().AnyAsync(Ct)));
    }

    [Fact]
    public async Task Current_manager_can_approve_and_only_an_admin_can_mark_paid()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var previous = await org.AddPersonAsync(Ct, "Previous Lead");
        var current = await org.AddPersonAsync(Ct, "Current Lead");
        var owner = await org.AddPersonAsync(Ct, manager: previous);
        var category = await org.AddCategoryAsync(Ct);
        using var claimant = await AuthedClient.ForAsync(owner, Ct);
        using var oldLead = await AuthedClient.ForAsync(previous, Ct);
        using var lead = await AuthedClient.ForAsync(current, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var request = await ExpenseTestData.FileAsync(claimant, category.Id, org.Today, Ct);
        await ChangeManagerAsync(org, owner, current);
        await ApproveAndPayAsync(claimant, oldLead, lead, admin, request.Id);
        var recipients = await org.ReadAsync(db =>
            db.Set<Notification>()
                .Where(note => note.EntityId == request.Id)
                .Select(note => note.RecipientId)
                .ToListAsync(Ct)
        );
        Assert.Equal(3, recipients.Count);
        Assert.Equal(2, recipients.Count(id => id == owner.Id));
        Assert.Contains(previous.Id, recipients);
    }

    [Fact]
    public async Task Sole_admins_expense_is_approved_and_paid_automatically()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var category = await org.AddCategoryAsync(Ct);
        using var client = await AuthedClient.ForAsync(org.Admin, Ct);
        var request = await ExpenseTestData.FileAsync(client, category.Id, org.Today, Ct);
        Assert.Equal(ExpenseRequestStatus.Paid, request.Status);
        Assert.Null(request.DecidedBy);
        Assert.Null(request.PaidBy);
        Assert.Equal(org.Today, request.PaidOn);
        Assert.False(request.Can.MarkPaid);
    }

    private static Task ChangeManagerAsync(
        TestOrganization org,
        TestPerson owner,
        TestPerson manager
    ) =>
        org.WriteAsync(
            async (_, db) =>
            {
                var employee = await db.Set<Employee>()
                    .SingleAsync(person => person.Id == owner.Id, Ct);
                var lead = await db.Set<Employee>()
                    .SingleAsync(person => person.Id == manager.Id, Ct);
                employee.ReportTo(lead);
            },
            Ct
        );

    private static async Task ApproveAndPayAsync(
        HttpClient owner,
        HttpClient oldLead,
        HttpClient lead,
        HttpClient admin,
        Guid id
    )
    {
        var path = $"/api/v1/expense-requests/{id}";
        using var own = await owner.PostAsJsonAsync($"{path}/approve", new { note = "" }, Ct);
        await Problems.AssertAsync(own, HttpStatusCode.Forbidden, "expenses.own_request");
        using var previous = await oldLead.PostAsJsonAsync(
            $"{path}/approve",
            new { note = "" },
            Ct
        );
        await Problems.AssertAsync(previous, HttpStatusCode.Forbidden, "common.forbidden");
        using var tooSoon = await admin.PostAsync($"{path}/mark-paid", null, Ct);
        await Problems.AssertAsync(tooSoon, HttpStatusCode.Conflict, "common.state_changed");

        using var approved = await lead.PostAsJsonAsync(
            $"{path}/approve",
            new { note = "Checked" },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        using var late = await owner.PostAsync($"{path}/withdraw", null, Ct);
        await Problems.AssertAsync(late, HttpStatusCode.Conflict, "common.state_changed");
        using var notAdmin = await lead.PostAsync($"{path}/mark-paid", null, Ct);
        await Problems.AssertAsync(notAdmin, HttpStatusCode.Forbidden, "common.forbidden");
        using var paid = await admin.PostAsync($"{path}/mark-paid", null, Ct);
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        using var paidTwice = await admin.PostAsync($"{path}/mark-paid", null, Ct);
        await Problems.AssertAsync(paidTwice, HttpStatusCode.Conflict, "common.state_changed");
    }
}

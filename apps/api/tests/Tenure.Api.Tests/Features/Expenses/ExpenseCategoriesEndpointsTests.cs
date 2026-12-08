using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Features.Expenses.ExpenseCategories;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

[Trait("Kind", "Integration")]
public sealed class ExpenseCategoriesEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Admin_manages_categories_and_any_employee_reads_definitions()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var employee = await AuthedClient.ForAsync(person, Ct);
        const string path = "/api/v1/expense-categories";
        var data = new
        {
            name = "Travel",
            icon = "train",
            color = "cyan",
            fields = new[]
            {
                new
                {
                    name = "Route number",
                    fieldType = "number",
                    isMandatory = false,
                },
            },
        };
        using var refused = await employee.PostAsJsonAsync(path, data, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        using var response = await admin.PostAsJsonAsync(path, data, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var category = await response.Content.ReadFromJsonAsync<ExpenseCategoryResponse>(
            ExpenseTestData.Json,
            Ct
        );
        var field = Assert.Single(category!.Fields);
        Assert.Equal("Route number", field.Name);
        using var duplicate = await admin.PostAsJsonAsync(path, new { name = " travel " }, Ct);
        await Problems.AssertAsync(duplicate, HttpStatusCode.Conflict, "common.conflict");
        using var options = await employee.GetAsync($"{path}/options", Ct);
        Assert.Equal(HttpStatusCode.OK, options.StatusCode);
        var available = await options.Content.ReadFromJsonAsync<ExpenseCategoryResponse[]>(
            ExpenseTestData.Json,
            Ct
        );
        Assert.Equal(field, Assert.Single(Assert.Single(available!).Fields));
        await RenameAsync(admin, $"/api/v1/expense-categories/{category.Id}", field.Id);
        using var deleted = await admin.DeleteAsync($"{path}/{category.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task Cannot_delete_a_category_referenced_by_an_expense_item()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await org.AddPersonAsync(Ct);
        using var employee = await AuthedClient.ForAsync(person, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var category = await org.AddCategoryAsync(Ct);
        await ExpenseTestData.FileAsync(employee, category.Id, org.Today, Ct);
        using var response = await admin.DeleteAsync(
            $"/api/v1/expense-categories/{category.Id}",
            Ct
        );
        await Problems.AssertAsync(response, HttpStatusCode.Conflict, "common.in_use");
    }

    [Fact]
    [Trait("Req", "X-72")]
    public async Task Swapping_field_names_preserves_their_ids_and_audits_the_original_names()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        const string path = "/api/v1/expense-categories";
        string[] originalNames = ["Alpha", "Beta"];
        using var created = await admin.PostAsJsonAsync(
            path,
            new
            {
                name = "Travel",
                fields = originalNames.Select(name => new { name, fieldType = "text" }),
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var category = (
            await created.Content.ReadFromJsonAsync<ExpenseCategoryResponse>(
                ExpenseTestData.Json,
                Ct
            )
        )!;
        var names = new[] { "Beta", "Alpha" };
        using var changed = await admin.PutAsJsonAsync(
            $"{path}/{category.Id}",
            new
            {
                name = category.Name,
                fields = category.Fields.Select(
                    (field, index) =>
                        new
                        {
                            fieldId = field.Id,
                            name = names[index],
                            fieldType = "text",
                        }
                ),
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var persisted = await admin.GetFromJsonAsync<ExpenseCategoryResponse>(
            $"{path}/{category.Id}",
            ExpenseTestData.Json,
            Ct
        );
        Assert.Equal(
            category.Fields.Select(field => field.Id),
            persisted!.Fields.Select(field => field.Id)
        );
        Assert.Equal(names, persisted.Fields.Select(field => field.Name), StringComparer.Ordinal);

        var audit = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .SingleAsync(e => e.EntityId == category.Id && e.Changes != null, Ct)
        );
        var change = Assert.Single(
            JsonSerializer.Deserialize<FieldChange[]>(audit.Changes!, ExpenseTestData.Json)!
        );
        Assert.Equal(new FieldChange("fieldsChanged", "Alpha, Beta", "Beta, Alpha"), change);
    }

    private static async Task RenameAsync(HttpClient admin, string path, Guid fieldId)
    {
        using var changed = await admin.PutAsJsonAsync(
            path,
            new
            {
                name = "Rail travel",
                icon = "train",
                color = "blue",
                fields = new[]
                {
                    new
                    {
                        fieldId = fieldId,
                        name = "Rail code",
                        fieldType = "text",
                        isMandatory = false,
                    },
                },
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
    }
}

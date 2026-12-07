using System.Net;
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

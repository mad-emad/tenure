using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Expenses.ExpenseRequests;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

internal static class ExpenseTestData
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static async Task<ExpenseCategory> AddCategoryAsync(
        this TestOrganization org,
        CancellationToken ct,
        string name = "Travel"
    )
    {
        var category = new ExpenseCategory(name, "");
        category.Change(name, "", "receipt", TagColor.Blue);
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(category);
                return Task.CompletedTask;
            },
            ct
        );
        return category;
    }

    public static ExpenseRequestInput Input(
        Guid categoryId,
        DateOnly date,
        Guid? itemId = null,
        decimal amount = 25.50m
    ) =>
        new()
        {
            Title = "Client trip",
            Items =
            [
                new()
                {
                    Title = "Rail fare",
                    CategoryId = categoryId,
                    SpentOn = date,
                    Amount = amount,
                    ItemId = itemId,
                },
            ],
        };

    public static async Task<ExpenseRequestResponse> FileAsync(
        HttpClient client,
        Guid categoryId,
        DateOnly date,
        CancellationToken ct
    )
    {
        using var response = await client.PostAsJsonAsync(
            "/api/v1/me/expense-requests",
            Input(categoryId, date),
            ct
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ExpenseRequestResponse>(Json, ct))!;
    }
}

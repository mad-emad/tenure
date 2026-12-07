using Tenure.Api.Common.Files;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

/// <summary>The Expenses module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class ExpensesSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/expense-categories"] = typeof(ExpenseCategory),
            ["/api/v1/expense-requests"] = typeof(ExpenseRequest),
            ["/api/v1/expense-requests/{id}/items"] = typeof(ExpenseItem),
            ["/api/v1/expense-requests/{id}/items/{itemId}/receipts"] = typeof(StoredFile),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["categoryId"] = typeof(ExpenseCategory),
            ["fieldId"] = typeof(ExpenseCategoryField),
            ["itemId"] = typeof(ExpenseItem),
        };
}

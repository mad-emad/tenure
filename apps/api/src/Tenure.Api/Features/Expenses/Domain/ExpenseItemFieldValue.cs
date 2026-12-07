using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Expenses.Domain;

/// <summary>
/// The value of one custom field on one item, as text in invariant format (03-data-model.md
/// DM-90). That the field belongs to the item's category is an application rule (DM-159).
/// </summary>
public sealed class ExpenseItemFieldValue : ITenantOwned, IAudited
{
    public const int ValueMaxLength = 500;

    private ExpenseItemFieldValue() { } // for EF Core

    public ExpenseItemFieldValue(Guid expenseItemId, Guid expenseCategoryFieldId, string value)
    {
        Id = Guid.CreateVersion7();
        ExpenseItemId = expenseItemId;
        ExpenseCategoryFieldId = expenseCategoryFieldId;
        Value = value;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid ExpenseItemId { get; private set; }
    public Guid ExpenseCategoryFieldId { get; private set; }
    public string Value { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>A new value for the same field, already checked against its type (X-71).</summary>
    public void Change(string value) => Value = value;
}

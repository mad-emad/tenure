using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Expenses.Domain;

/// <summary>One expense inside a request; receipts are stored files (03-data-model.md DM-89).</summary>
public sealed class ExpenseItem : ITenantOwned, IAudited
{
    public const int TitleMaxLength = 200;
    public const int BillNumberMaxLength = 50;
    public const int DetailsMaxLength = 500;

    private ExpenseItem() { } // for EF Core

    public ExpenseItem(
        Guid expenseRequestId,
        Guid expenseCategoryId,
        string title,
        DateOnly spentOn,
        decimal amount
    )
    {
        Id = Guid.CreateVersion7();
        ExpenseRequestId = expenseRequestId;
        ExpenseCategoryId = expenseCategoryId;
        Title = title;
        SpentOn = spentOn;
        Amount = amount;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid ExpenseRequestId { get; private set; }
    public Guid ExpenseCategoryId { get; private set; }
    public string Title { get; private set; } = "";
    public DateOnly SpentOn { get; private set; }
    public decimal Amount { get; private set; }

    /// <summary>Receipt or invoice number.</summary>
    public string BillNumber { get; private set; } = "";

    public string Details { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Sets every editable field of the item (EXP-12, EXP-14).</summary>
    public void Change(
        Guid expenseCategoryId,
        string title,
        DateOnly spentOn,
        decimal amount,
        string billNumber,
        string details
    )
    {
        ExpenseCategoryId = expenseCategoryId;
        Title = title;
        SpentOn = spentOn;
        Amount = amount;
        BillNumber = billNumber;
        Details = details;
    }
}

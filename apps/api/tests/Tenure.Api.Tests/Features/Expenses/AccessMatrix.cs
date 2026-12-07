using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

/// <summary>The Expenses module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class ExpensesAccessMatrix : IAccessMatrix
{
    private const AccessWords Decider = AccessWords.Manager | AccessWords.Admin;

    public IEnumerable<AccessRow> Rows =>
        [
            // Categories: anyone signed in reads categories/options to file; Admins manage them (EXP-01).
            new("GET", "/api/v1/expense-categories", AccessWords.Admin),
            new("GET", "/api/v1/expense-categories/options", AccessWords.Any),
            new("GET", "/api/v1/expense-categories/{id:guid}", AccessWords.Any),
            new("POST", "/api/v1/expense-categories", AccessWords.Admin),
            new("PUT", "/api/v1/expense-categories/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/expense-categories/{id:guid}", AccessWords.Admin),
            // Self-service, team and organization lists (EXP-30 to EXP-32, AUTHZ-09).
            new("GET", "/api/v1/me/expense-requests", AccessWords.Self),
            new("POST", "/api/v1/me/expense-requests", AccessWords.Self),
            new("GET", "/api/v1/team/expense-requests", AccessWords.Manager),
            new("GET", "/api/v1/expense-requests", AccessWords.Admin),
            // Request detail, owner changes, receipts and decisions (EXP-14 to EXP-25).
            new("GET", "/api/v1/expense-requests/{id:guid}", AccessWords.Self | Decider),
            new("PUT", "/api/v1/expense-requests/{id:guid}", AccessWords.Self),
            new("POST", "/api/v1/expense-requests/{id:guid}/withdraw", AccessWords.Self),
            new("POST", "/api/v1/expense-requests/{id:guid}/approve", Decider),
            new("POST", "/api/v1/expense-requests/{id:guid}/reject", Decider),
            new("POST", "/api/v1/expense-requests/{id:guid}/mark-paid", AccessWords.Admin),
            new(
                "POST",
                "/api/v1/expense-requests/{id:guid}/items/{itemId:guid}/receipts",
                AccessWords.Self
            ),
            new(
                "DELETE",
                "/api/v1/expense-requests/{id:guid}/items/{itemId:guid}/receipts/{receiptId:guid}",
                AccessWords.Self
            ),
            // Summary: Admins only (EXP-40).
            new("GET", "/api/v1/expense-summary", AccessWords.Admin),
        ];
}

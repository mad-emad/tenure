using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Expenses.ExpenseRequests;

namespace Tenure.Api.Features.Expenses;

internal sealed class ExpenseReceiptFileReadRule(Access access, AppDbContext db) : IFileReadRule
{
    public FileOwnerKind OwnerKind => FileOwnerKind.ExpenseItemAttachment;

    public async Task<bool> CanReadAsync(Guid itemId, CancellationToken ct)
    {
        var owner = await (
            from item in db.Set<ExpenseItem>()
            join request in db.Set<ExpenseRequest>() on item.ExpenseRequestId equals request.Id
            where item.Id == itemId
            select (Guid?)request.EmployeeId
        ).SingleOrDefaultAsync(ct);

        return owner is { } employeeId
            && await ExpenseDecision.CanReadAsync(access, employeeId, ct);
    }
}

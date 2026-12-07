using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Expenses.ExpenseRequests;

namespace Tenure.Api.Common.Files;

/// <summary>
/// "Allowed exactly when the caller may read the record it belongs to" (04-security.md SEC-52,
/// matrix Files). Pictures and logos are directory-level data that anyone signed in reads. A kind
/// without a module read rule answers Admin only.
/// </summary>
public sealed class FileReadRules(Access access, AppDbContext db)
{
    public Task<bool> CanReadAsync(StoredFile file, CancellationToken ct) =>
        file.OwnerKind switch
        {
            FileOwnerKind.OrganizationLogo
            or FileOwnerKind.OrganizationHeroImage
            or FileOwnerKind.MilestoneImage
            or FileOwnerKind.BoardMemberPicture
            or FileOwnerKind.CompanyLogo
            or FileOwnerKind.EmployeePicture => Task.FromResult(true),
            FileOwnerKind.ExpenseItemAttachment => CanReadExpenseReceiptAsync(file.OwnerId, ct),
            _ => Task.FromResult(access.IsAdmin),
        };

    private async Task<bool> CanReadExpenseReceiptAsync(Guid itemId, CancellationToken ct)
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

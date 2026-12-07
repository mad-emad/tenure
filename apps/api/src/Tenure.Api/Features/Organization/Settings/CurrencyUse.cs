using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Organization.Settings;

/// <summary>
/// Whether the organization holds any amount (ORG-04): a basic salary or a component amount on a
/// pay structure, an offer's salary, a loan or an expense. Every person has a pay structure of
/// 0.00 from the day they are added (DM-70), so an empty one does not count as an amount.
/// </summary>
public static class CurrencyUse
{
    public static async Task<bool> AnyAmountAsync(AppDbContext db, CancellationToken ct) =>
        await db.Set<PayStructure>().AnyAsync(p => p.BasicSalary != 0, ct)
        || await db.Set<PayStructureComponent>().AnyAsync(ct)
        || await db.Set<JobOffer>().AnyAsync(o => o.BasicSalary != null, ct)
        || await db.Set<Loan>().AnyAsync(ct)
        || await db.Set<ExpenseItem>().AnyAsync(ct);
}

using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Identity.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.People;

/// <summary>
/// Interim: writes that People needs on entities whose behaviour other owners keep (the account
/// is Identity's, the organization row Organization's, the pay structure Compensation's). They go
/// through the change tracker, as the audit interceptor does, until the owners add the entity
/// methods requested in the WP-11 report; then each call here becomes that method and this file
/// is deleted. No mapped shape changes.
/// </summary>
public static class PendingEntityMethods
{
    /// <summary>Account.ChangeKind: an Employee holds no compensation permission (PPL-86).</summary>
    public static void ChangeKind(AppDbContext db, Account account, AccountKind kind)
    {
        var entry = db.Entry(account);
        entry.Property(a => a.Kind).CurrentValue = kind;
        if (kind != AccountKind.Admin)
        {
            entry.Property(a => a.HasCompensationPermission).CurrentValue = false;
        }
    }

    /// <summary>Account.SetCompensationPermission: only an Admin holds it (PPL-86).</summary>
    public static void SetCompensationPermission(AppDbContext db, Account account, bool holds) =>
        db.Entry(account).Property(a => a.HasCompensationPermission).CurrentValue =
            holds && account.Kind == AccountKind.Admin;

    /// <summary>Organization.RaiseNextEmployeeNumber: the counter never goes down (PPL-12, PPL-13).</summary>
    public static void RaiseNextEmployeeNumber(
        AppDbContext db,
        OrganizationRow organization,
        int next
    )
    {
        if (next > organization.NextEmployeeNumber)
        {
            db.Entry(organization).Property(o => o.NextEmployeeNumber).CurrentValue = next;
        }
    }

    /// <summary>Organization.ChangeEmployeeNumberPrefix, for the demo organization (09-demo.md §5.2).</summary>
    public static void ChangeEmployeeNumberPrefix(
        AppDbContext db,
        OrganizationRow organization,
        string prefix
    ) => db.Entry(organization).Property(o => o.EmployeeNumberPrefix).CurrentValue = prefix;

    /// <summary>PayStructure.SetBasicSalary, for "Hire" with the offer's salary (PPL-31).</summary>
    public static void SetBasicSalary(AppDbContext db, PayStructure pay, decimal basicSalary) =>
        db.Entry(pay).Property(p => p.BasicSalary).CurrentValue = basicSalary;
}

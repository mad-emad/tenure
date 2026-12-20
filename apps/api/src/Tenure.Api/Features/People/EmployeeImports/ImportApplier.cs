using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.People.Employees;

namespace Tenure.Api.Features.People.EmployeeImports;

/// <summary>
/// Applies a plan without errors in the caller's transaction (PPL-51, PPL-56, PPL-57): new
/// people are created Invited with no invitation, matched people get the non-empty cells, every
/// person gets one audit event and the import one more. A row without a number takes the next
/// number from the counter, skipping one that exists or appears in the file; after the rows the
/// counter moves as PPL-13 says (D79).
/// </summary>
public sealed class ImportApplier(
    AppDbContext db,
    RowLocks locks,
    PeopleGuards guards,
    OrphanedApprovals approvals,
    PersonWriter writer,
    IActivityLog activity
)
{
    public async Task<(int Created, int Updated)> ApplyAsync(
        ImportPlan plan,
        string fileName,
        CancellationToken ct
    )
    {
        await guards.LockAsync(ct);
        var creates = plan.Rows.Where(r => r.Action == ImportRowAction.Create).ToList();
        var updates = plan.Rows.Where(r => r.Action == ImportRowAction.Update).ToList();
        await guards.EnsurePeopleLimitAsync(creates.Count, ct);

        var taken = await TakenNumbersAsync(plan, ct);
        foreach (var row in creates)
        {
            var (employee, _) = await writer.AddAsync(
                NewFields(row.Values),
                row.Values.ShiftId!.Value,
                ct,
                row.EmployeeNumber ?? await NextFreeNumberAsync(taken, ct),
                row.PersonId,
                checkLimit: false
            );
            activity.Record(ActivityAction.Created, employee);
        }

        var organization = await RaiseCounterAsync(plan, ct);

        // The new people exist before anyone is made to report to them.
        await db.SaveChangesAsync(ct);
        var managed = creates.Where(r => r.Values.ManagerId is not null).Select(r => r.PersonId);
        var ids = updates.Select(r => r.PersonId).Concat(managed).ToList();
        var employees = await db.Set<Employee>()
            .Where(e => ids.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, ct);
        var accounts = await db.Set<Account>()
            .Where(a => ids.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, ct);
        foreach (var row in creates.Where(r => r.Values.ManagerId is not null))
        {
            employees[row.PersonId].ReportTo(row.Values.ManagerId);
        }

        foreach (var row in updates)
        {
            await UpdateAsync(employees[row.PersonId], accounts[row.PersonId], row.Values, ct);
        }

        activity.Record(
            ActivityAction.Imported,
            organization,
            $"{fileName}: {creates.Count} created, {updates.Count} updated"
        );
        await db.SaveChangesAsync(ct);

        // A new reporting line can leave a Waiting step with no eligible decider (X-47).
        await approvals.TakeOrphanedStepsAsync(ct);
        await db.SaveChangesAsync(ct);
        return (creates.Count, updates.Count);
    }

    // Every number in use or brought by the file, normalized (PPL-10).
    private async Task<HashSet<string>> TakenNumbersAsync(ImportPlan plan, CancellationToken ct)
    {
        var existing = await db.Set<Employee>().Select(e => e.EmployeeNumber).ToListAsync(ct);
        return existing
            .Concat(plan.Rows.Select(r => r.EmployeeNumber).OfType<string>())
            .Select(PeopleRules.NormalizeNumber)
            .ToHashSet(StringComparer.Ordinal);
    }

    // The worked example of PPL-13: a blank row takes the counter's next number (D79).
    private async Task<string> NextFreeNumberAsync(HashSet<string> taken, CancellationToken ct)
    {
        while (true)
        {
            var number = await locks.NextEmployeeNumberAsync(ct);
            if (taken.Add(PeopleRules.NormalizeNumber(number)))
            {
                return number;
            }
        }
    }

    private async Task<Organization.Domain.Organization> RaiseCounterAsync(
        ImportPlan plan,
        CancellationToken ct
    )
    {
        // The allocations above moved the counter in the database, not in a tracked copy.
        var organization = await guards.OrganizationAsync(ct);
        await db.Entry(organization).ReloadAsync(ct);
        organization.RaiseNextEmployeeNumber(
            PeopleRules.CounterAfterImport(
                organization.NextEmployeeNumber,
                organization.EmployeeNumberPrefix,
                plan.Rows.Select(r => r.EmployeeNumber).OfType<string>()
            )
        );
        return organization;
    }

    private async Task UpdateAsync(
        Employee employee,
        Account account,
        ImportValues v,
        CancellationToken ct
    )
    {
        var fields = new PersonFields
        {
            Name = v.Name ?? employee.Name,
            WorkEmail = v.WorkEmail ?? account.Email ?? "",
            CompanyId = v.CompanyId ?? employee.CompanyId,
            DepartmentId = v.DepartmentId ?? employee.DepartmentId,
            ReportingManagerId = v.ManagerId ?? employee.ReportingManagerId,
            JobTitle = v.JobTitle ?? employee.JobTitle,
            JoiningDate = v.JoiningDate ?? employee.JoiningDate,
            WorkType = v.WorkType ?? employee.WorkType,
            TimeType = v.TimeType ?? employee.TimeType,
            NoticePeriod = v.NoticePeriod ?? employee.NoticePeriod,
            WorkLocation = v.WorkLocation ?? employee.WorkLocation,
            Gender = v.Gender ?? employee.Gender,
            DateOfBirth = v.DateOfBirth ?? employee.DateOfBirth,
            Nationality = v.Nationality ?? employee.Nationality,
            MaritalStatus = v.MaritalStatus ?? employee.MaritalStatus,
            Phone = v.Phone ?? employee.Phone,
            PersonalEmail = v.PersonalEmail ?? employee.PersonalEmail,
            Address = v.Address ?? employee.Address,
            EmergencyContactName = v.EmergencyContactName ?? employee.EmergencyContactName,
            EmergencyContactPhone = v.EmergencyContactPhone ?? employee.EmergencyContactPhone,
            EmergencyContactRelation = v.EmergencyContactRelation
                ?? employee.EmergencyContactRelation,
        };
        var changes = UpdateEmployee.Compare(employee, fields);
        changes.Add("workEmail", account.Email, fields.WorkEmail);
        if (!changes.Any)
        {
            return;
        }

        if (fields.JoiningDate < employee.JoiningDate)
        {
            await writer.MoveFirstShiftAsync(employee.Id, fields.JoiningDate, ct);
        }

        PersonWriter.Apply(employee, fields);
        if (!string.Equals(account.Email, fields.WorkEmail, StringComparison.Ordinal))
        {
            await writer.ChangeWorkEmailAsync(account, fields.WorkEmail, ct);
        }

        activity.Record(
            ActivityAction.Updated,
            employee,
            new ActivityDetails(await changes.NamedAsync(db, ct))
        );
    }

    private static PersonFields NewFields(ImportValues v) =>
        new()
        {
            Name = v.Name!,
            WorkEmail = v.WorkEmail!,
            CompanyId = v.CompanyId!.Value,
            DepartmentId = v.DepartmentId,
            JobTitle = v.JobTitle ?? "",
            JoiningDate = v.JoiningDate!.Value,
            WorkType = v.WorkType ?? WorkType.Permanent,
            TimeType = v.TimeType ?? TimeType.FullTime,
            NoticePeriod = v.NoticePeriod ?? NoticePeriod.None,
            WorkLocation = v.WorkLocation ?? "",
            Gender = v.Gender,
            DateOfBirth = v.DateOfBirth,
            Nationality = v.Nationality ?? "",
            MaritalStatus = v.MaritalStatus,
            Phone = v.Phone ?? "",
            PersonalEmail = v.PersonalEmail ?? "",
            Address = v.Address ?? "",
            EmergencyContactName = v.EmergencyContactName ?? "",
            EmergencyContactPhone = v.EmergencyContactPhone ?? "",
            EmergencyContactRelation = v.EmergencyContactRelation ?? "",
        };
}

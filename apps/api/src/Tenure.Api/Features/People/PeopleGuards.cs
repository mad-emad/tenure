using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.People;

/// <summary>
/// The checks several People use cases share: the last Admin and the last compensation holder
/// (PPL-49, PPL-86, DM-151), the reporting line (ORG-31, ORG-32, DM-152), the protected demo
/// people (DEMO-22) and the demo's people limit (DEMO-55). Every check that counts or walks rows first locks the organization's row, so
/// two concurrent changes are checked one after the other; callers run inside a transaction.
/// </summary>
public sealed class PeopleGuards(AppDbContext db, RowLocks locks, OrgClock clock)
{
    public const int DemoPeopleLimit = 100;

    private bool _locked;

    public Task<OrganizationRow> OrganizationAsync(CancellationToken ct) =>
        db.CurrentOrganization.SingleAsync(ct);

    /// <summary>Locks the organization row once per request (DM-151).</summary>
    public async Task LockAsync(CancellationToken ct)
    {
        if (!_locked)
        {
            await locks.LockOrganizationAsync(ct);
            _locked = true;
        }
    }

    /// <summary>The person, tracked, with their account and lifecycle state today; 404 if unknown.</summary>
    public async Task<Person> LoadAsync(Guid id, CancellationToken ct)
    {
        var employee = await db.RequireAsync<Employee>(id, ct);
        var account = await db.Set<Account>().SingleAsync(a => a.Id == id, ct);
        return new Person(
            employee,
            account,
            PeopleRules.StateOf(employee.EndDate, account.ActivatedAt is not null, clock.Today)
        );
    }

    /// <summary>409 <c>common.state_changed</c> unless the person is in one of the states.</summary>
    public static void EnsureState(Person person, params LifecycleState[] allowed)
    {
        if (!allowed.Contains(person.State))
        {
            throw DomainException.StateChanged(person.State);
        }
    }

    /// <summary>403 <c>demo.person_protected</c> for one of the three demo people (DEMO-22, AUTHZ-21).</summary>
    public async Task EnsureNotDemoPersonAsync(Guid employeeId, CancellationToken ct)
    {
        if (await IsDemoPersonAsync(employeeId, ct))
        {
            throw DemoRestrictions.PersonProtected();
        }
    }

    /// <summary>One of the three demo people of a demo organization (DEMO-22).</summary>
    public async Task<bool> IsDemoPersonAsync(Guid employeeId, CancellationToken ct)
    {
        var organization = await OrganizationAsync(ct);
        return organization.IsDemo
            && (
                organization.DemoAdminId == employeeId
                || organization.DemoTeamLeadId == employeeId
                || organization.DemoContributorId == employeeId
            );
    }

    /// <summary>422 <c>demo.people_limit</c> when the demo organization would pass 100 people (DEMO-55).</summary>
    public async Task EnsurePeopleLimitAsync(int adding, CancellationToken ct)
    {
        var organization = await OrganizationAsync(ct);
        if (
            organization.IsDemo
            && await db.Set<Employee>().CountAsync(ct) + adding > DemoPeopleLimit
        )
        {
            throw DemoRestrictions.PeopleLimit();
        }
    }

    /// <summary>
    /// Refuses a change to <paramref name="targetId"/> that would leave no Admin who can act
    /// (409 <c>people.last_admin</c>) or no such Admin holding the compensation permission (409
    /// <c>people.last_compensation_holder</c>). The two flags say whether the target still counts
    /// after the change (PPL-49, PPL-86, AUTHZ-15, AUTHZ-17).
    /// </summary>
    public async Task EnsureLeavesAdminsAsync(
        Guid targetId,
        bool targetRemainsAdmin,
        bool targetRemainsHolder,
        CancellationToken ct
    )
    {
        await LockAsync(ct);
        var others = await (
            from account in db.Set<Account>()
            join employee in db.Set<Employee>() on account.Id equals employee.Id
            where
                account.Id != targetId
                && account.Kind == AccountKind.Admin
                && account.ActivatedAt != null
                && account.AccessSuspendedAt == null
                && employee.EndDate == null
            select account.HasCompensationPermission
        ).ToListAsync(ct);

        if (others.Count == 0 && !targetRemainsAdmin)
        {
            throw new DomainException(PeopleErrors.LastAdmin);
        }

        if (!others.Contains(true) && !targetRemainsHolder)
        {
            throw new DomainException(PeopleErrors.LastCompensationHolder);
        }
    }

    /// <summary>
    /// Whether the person is an Admin who can act today, and whether they also hold the
    /// compensation permission (PPL-49's definition).
    /// </summary>
    public async Task<(bool Admin, bool Holder)> AdminStandingAsync(
        Guid employeeId,
        CancellationToken ct
    )
    {
        var facts = await (
            from account in db.Set<Account>()
            join employee in db.Set<Employee>() on account.Id equals employee.Id
            where account.Id == employeeId
            select new
            {
                IsAdmin = account.Kind == AccountKind.Admin,
                Activated = account.ActivatedAt != null,
                Suspended = account.AccessSuspendedAt != null,
                employee.EndDate,
                account.HasCompensationPermission,
            }
        ).SingleOrDefaultAsync(ct);
        if (facts is null)
        {
            return (false, false);
        }

        var admin = PeopleRules.CanAct(
            facts.IsAdmin,
            facts.Activated,
            facts.Suspended,
            facts.EndDate
        );
        return (admin, admin && facts.HasCompensationPermission);
    }

    /// <summary>
    /// Checks a proposed reporting manager (ORG-30 to ORG-32, DM-152): it resolves in the
    /// organization (422 <c>common.invalid_reference</c>), is not the person, has not ended
    /// (422 <c>people.manager_ended</c>) and closes no loop (422 <c>people.hierarchy_cycle</c>).
    /// </summary>
    public async Task EnsureManagerAsync(
        Guid personId,
        Guid managerId,
        string field,
        CancellationToken ct
    )
    {
        if (managerId == personId)
        {
            throw new DomainException(PeopleErrors.HierarchyCycle);
        }

        var manager = await db.RequireReferenceAsync<Employee>(managerId, field, ct);
        if (manager.HasEnded(clock.Today))
        {
            throw new DomainException(PeopleErrors.ManagerEnded);
        }

        await LockAsync(ct);
        if (Hierarchy.WouldCycle(personId, managerId, await ManagerMapAsync(ct)))
        {
            throw new DomainException(PeopleErrors.HierarchyCycle);
        }
    }

    /// <summary>
    /// Why a person's joining date cannot move to <paramref name="joiningDate"/>, or null: it must
    /// stay on or before their recorded end date (PPL-80) and the last working day of a Waiting exit
    /// (EXIT-03), which its approval records as the end date.
    /// </summary>
    public async Task<string?> JoiningDateProblemAsync(
        Guid employeeId,
        DateOnly joiningDate,
        DateOnly? endDate,
        CancellationToken ct
    )
    {
        if (endDate is { } end && joiningDate > end)
        {
            return "The joining date cannot be after the end date.";
        }

        var waitingExit = await db.Set<ExitRequest>()
            .AnyAsync(
                e =>
                    e.EmployeeId == employeeId
                    && e.Status == ExitRequestStatus.Waiting
                    && e.LastWorkingDate < joiningDate,
                ct
            );
        return waitingExit
            ? "The joining date cannot be after the last working day of a waiting exit."
            : null;
    }

    /// <summary>
    /// PPL-06: the person has check-ins, leave days or attendance corrections dated before
    /// <paramref name="joiningDate"/>.
    /// </summary>
    public async Task EnsureNoRecordsBeforeAsync(
        Guid employeeId,
        DateOnly joiningDate,
        CancellationToken ct
    )
    {
        if (await HasRecordsBeforeAsync(employeeId, joiningDate, ct))
        {
            throw new DomainException(PeopleErrors.JoiningDateAfterRecords);
        }
    }

    public async Task<bool> HasRecordsBeforeAsync(
        Guid employeeId,
        DateOnly joiningDate,
        CancellationToken ct
    ) =>
        await db.Set<AttendanceDay>()
            .AnyAsync(d => d.EmployeeId == employeeId && d.Date < joiningDate, ct)
        || await db.Set<LeaveRequestDay>()
            .AnyAsync(d => d.EmployeeId == employeeId && d.IsActive && d.Date < joiningDate, ct)
        || await db.Set<AttendanceCorrection>()
            .AnyAsync(c => c.EmployeeId == employeeId && c.Date < joiningDate, ct);

    /// <summary>PPL-80: the person has check-ins dated after <paramref name="endDate"/>.</summary>
    public async Task EnsureNoCheckInsAfterAsync(
        Guid employeeId,
        DateOnly endDate,
        CancellationToken ct
    )
    {
        if (
            await db.Set<AttendanceDay>()
                .AnyAsync(d => d.EmployeeId == employeeId && d.Date > endDate, ct)
        )
        {
            throw new DomainException(PeopleErrors.RecordsAfterEndDate);
        }
    }

    /// <summary>
    /// Every person's reporting manager, as one query (ORG-38), with the changes of this unit of
    /// work not yet saved, so several reassignments of one request cannot close a loop together.
    /// </summary>
    public async Task<IReadOnlyDictionary<Guid, Guid?>> ManagerMapAsync(CancellationToken ct)
    {
        var map = await db.Set<Employee>()
            .AsNoTracking()
            .Select(e => new { e.Id, e.ReportingManagerId })
            .ToDictionaryAsync(e => e.Id, e => e.ReportingManagerId, ct);
        foreach (var entry in db.ChangeTracker.Entries<Employee>())
        {
            if (entry.State == EntityState.Deleted)
            {
                map.Remove(entry.Entity.Id);
            }
            else
            {
                map[entry.Entity.Id] = entry.Entity.ReportingManagerId;
            }
        }

        return map;
    }
}

/// <summary>A person loaded for a lifecycle action: both rows tracked, the state derived today.</summary>
public sealed record Person(Employee Employee, Account Account, LifecycleState State);

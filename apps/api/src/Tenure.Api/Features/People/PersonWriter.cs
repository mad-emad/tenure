using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People;

/// <summary>Every non-pay field a new person may be given (PPL-02, PPL-30).</summary>
public sealed record PersonFields
{
    public required string Name { get; init; }
    public required string WorkEmail { get; init; }
    public required Guid CompanyId { get; init; }
    public Guid? DepartmentId { get; init; }
    public Guid? ReportingManagerId { get; init; }
    public string JobTitle { get; init; } = "";
    public required DateOnly JoiningDate { get; init; }
    public WorkType WorkType { get; init; } = WorkType.Permanent;
    public TimeType TimeType { get; init; } = TimeType.FullTime;
    public NoticePeriod NoticePeriod { get; init; } = NoticePeriod.None;
    public string WorkLocation { get; init; } = "";
    public Gender? Gender { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public string Nationality { get; init; } = "";
    public MaritalStatus? MaritalStatus { get; init; }
    public string Phone { get; init; } = "";
    public string PersonalEmail { get; init; } = "";
    public string Address { get; init; } = "";
    public string EmergencyContactName { get; init; } = "";
    public string EmergencyContactPhone { get; init; } = "";
    public string EmergencyContactRelation { get; init; } = "";
}

/// <summary>
/// The one way a person is created, by the form, by "Hire" and by import (PPL-30, PPL-31,
/// PPL-56): every part is checked before anything is written; then the person, the number, the
/// Invited account, the first shift assignment and the default pay structure are added to the
/// unit of work (05-architecture.md API-07 lets People write the last two directly). The caller
/// saves inside its transaction, because the number is taken from the locked counter (PPL-11).
/// </summary>
public sealed class PersonWriter(
    AppDbContext db,
    RowLocks locks,
    PeopleGuards guards,
    OrgClock clock
)
{
    /// <summary>The checks of PPL-30 that need data; <paramref name="prefix"/> names the fields.</summary>
    public async Task ValidateAsync(
        PersonFields fields,
        Guid shiftId,
        CancellationToken ct,
        string prefix = ""
    )
    {
        await db.RequireReferenceAsync<Company>(fields.CompanyId, prefix + "companyId", ct);
        if (fields.DepartmentId is { } departmentId)
        {
            await db.RequireReferenceAsync<Department>(departmentId, prefix + "departmentId", ct);
        }

        await db.RequireReferenceAsync<Shift>(shiftId, prefix + "shiftId", ct);
        EnsureJoiningDate(fields.JoiningDate, prefix + "joiningDate");
        EnsureDateOfBirth(fields.DateOfBirth, prefix + "dateOfBirth");
        await EnsureEmailFreeAsync(fields.WorkEmail, null, prefix + "workEmail", ct);
        if (fields.ReportingManagerId is { } managerId)
        {
            // A new person has no reports yet, so no loop is possible (ORG-31).
            var manager = await db.RequireReferenceAsync<Employee>(
                managerId,
                prefix + "reportingManagerId",
                ct
            );
            if (manager.HasEnded(clock.Today))
            {
                throw new DomainException(PeopleErrors.ManagerEnded);
            }
        }
    }

    /// <summary>A joining date at most 365 days after today (PPL-30, PPL-85).</summary>
    public void EnsureJoiningDate(DateOnly joiningDate, string field)
    {
        if (joiningDate > clock.Today.AddDays(PeopleRules.MaxDaysAhead))
        {
            throw new InvalidRequestException(
                field,
                "The joining date can be at most 365 days from today."
            );
        }
    }

    /// <summary>The work email is unique in the organization, compared normalized (PPL-05).</summary>
    public void EnsureDateOfBirth(DateOnly? dateOfBirth, string field)
    {
        if (!PeopleRules.IsValidDateOfBirth(dateOfBirth, clock.Today))
        {
            throw new InvalidRequestException(
                field,
                "The date of birth must be between 1900-01-01 and today."
            );
        }
    }

    public async Task EnsureEmailFreeAsync(
        string email,
        Guid? exceptId,
        string field,
        CancellationToken ct
    )
    {
        var normalized = Account.Normalize(email);
        if (
            await db.Set<Account>()
                .AnyAsync(a => a.NormalizedEmail == normalized && a.Id != exceptId, ct)
        )
        {
            throw DomainException.Taken(field);
        }
    }

    /// <summary>
    /// Adds the person and their parts (PPL-40). <paramref name="employeeNumber"/> is an
    /// imported number (PPL-53); without it the next number is allocated (PPL-11).
    /// </summary>
    public async Task<(Employee Employee, Account Account)> AddAsync(
        PersonFields fields,
        Guid shiftId,
        CancellationToken ct,
        string? employeeNumber = null,
        Guid? id = null,
        bool checkLimit = true
    )
    {
        if (checkLimit)
        {
            await guards.EnsurePeopleLimitAsync(1, ct);
        }

        var number = employeeNumber ?? await locks.NextEmployeeNumberAsync(ct);
        var employee = new Employee(
            id ?? Guid.CreateVersion7(),
            number,
            fields.Name,
            fields.CompanyId,
            fields.JoiningDate
        );
        Apply(employee, fields);
        var account = new Account(employee.Id, fields.WorkEmail, AccountKind.Employee, false);
        db.AddRange(
            employee,
            account,
            new ShiftAssignment(employee.Id, shiftId, fields.JoiningDate, ""),
            new PayStructure(employee.Id)
        );
        return (employee, account);
    }

    /// <summary>Copies the fields one by one (AUTHZ-31).</summary>
    /// <summary>
    /// SHF-24: the earliest shift change moves to a new joining date that lies before it. The
    /// shift assignment has no method to move its date yet, so the row is replaced with one for
    /// the same shift.
    /// </summary>
    public async Task MoveFirstShiftAsync(
        Guid employeeId,
        DateOnly joiningDate,
        CancellationToken ct
    )
    {
        var first = await db.Set<ShiftAssignment>()
            .Where(s => s.EmployeeId == employeeId)
            .OrderBy(s => s.StartsOn)
            .FirstOrDefaultAsync(ct);
        if (first is not null && first.StartsOn > joiningDate)
        {
            db.Remove(first);
            db.Add(new ShiftAssignment(employeeId, first.ShiftId, joiningDate, first.Note));
        }
    }

    /// <summary>
    /// Records the end of employment and deletes the shift changes dated after the last working
    /// day (PPL-44, SHF-27, EXIT-23).
    /// </summary>
    public async Task EndAsync(
        Employee employee,
        DateOnly lastWorkingDay,
        EmploymentEndReason reason,
        CancellationToken ct
    )
    {
        employee.EndEmployment(lastWorkingDay, reason);
        db.RemoveRange(
            await db.Set<ShiftAssignment>()
                .Where(s => s.EmployeeId == employee.Id && s.StartsOn > lastWorkingDay)
                .ToListAsync(ct)
        );
    }

    public static void Apply(Employee employee, PersonFields fields)
    {
        employee.Rename(fields.Name);
        employee.ChangeEmployment(
            fields.CompanyId,
            fields.JobTitle,
            fields.JoiningDate,
            fields.WorkType,
            fields.TimeType,
            fields.NoticePeriod,
            fields.WorkLocation
        );
        employee.AssignDepartment(fields.DepartmentId);
        employee.ReportTo(fields.ReportingManagerId);
        employee.ChangePersonalDetails(
            fields.Gender,
            fields.DateOfBirth,
            fields.Nationality,
            fields.MaritalStatus
        );
        employee.ChangeContactDetails(
            fields.Phone,
            fields.PersonalEmail,
            fields.Address,
            fields.EmergencyContactName,
            fields.EmergencyContactPhone,
            fields.EmergencyContactRelation
        );
    }
}

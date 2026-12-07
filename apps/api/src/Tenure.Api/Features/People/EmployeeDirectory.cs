using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People;

/// <summary>
/// The person lifecycle other modules use (05-architecture.md §3.4): "Hire" creates the person
/// through the same use case as the form (PPL-31), and an approved exit checks the last Admin and
/// then records the end (EXIT-22, EXIT-23). Each method adds to the caller's unit of work; the
/// caller saves inside its transaction.
/// </summary>
public sealed class EmployeeDirectory(
    AppDbContext db,
    PersonWriter writer,
    PeopleGuards guards,
    IActivityLog activity
) : IEmployeeDirectory
{
    public async Task<Guid> CreateEmployeeAsync(NewEmployee input, CancellationToken ct)
    {
        var fields = new PersonFields
        {
            Name = input.Name,
            WorkEmail = input.WorkEmail,
            CompanyId = input.CompanyId,
            DepartmentId = input.DepartmentId,
            ReportingManagerId = input.ReportingManagerId,
            JobTitle = input.JobTitle,
            JoiningDate = input.JoiningDate,
        };
        await writer.ValidateAsync(fields, input.ShiftId, ct);
        var (employee, _) = await writer.AddAsync(fields, input.ShiftId, ct);
        if (input.BasicSalary is { } salary)
        {
            var pay = db
                .ChangeTracker.Entries<PayStructure>()
                .Single(e => e.Entity.EmployeeId == employee.Id)
                .Entity;
            PendingEntityMethods.SetBasicSalary(db, pay, salary);
        }

        activity.Record(ActivityAction.Created, employee);
        return employee.Id;
    }

    // The person no longer counts once they leave; everyone else is counted after the lock (DM-151).
    public Task EnsureMayLeaveAsync(Guid employeeId, CancellationToken ct) =>
        guards.EnsureLeavesAdminsAsync(employeeId, false, false, ct);

    public async Task EndEmploymentAsync(
        Guid employeeId,
        DateOnly lastWorkingDay,
        EmploymentEndReason reason,
        CancellationToken ct
    )
    {
        var employee = await db.RequireAsync<Employee>(employeeId, ct);
        var previous = employee.EndDate;
        await writer.EndAsync(employee, lastWorkingDay, reason, ct);
        activity.Record(
            ActivityAction.EmploymentEnded,
            employee,
            new ActivityDetails([
                new FieldChange(
                    "endDate",
                    PeopleFormat.Date(previous),
                    PeopleFormat.Date(lastWorkingDay)
                ),
                new FieldChange("endReason", null, reason.ToString()),
            ])
        );
    }
}

using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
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
    LinkIssuer links,
    PeopleGuards guards,
    IActivityLog activity
) : IEmployeeDirectory
{
    public async Task<CreatedEmployee> CreateEmployeeAsync(NewEmployee input, CancellationToken ct)
    {
        await writer.ValidateAsync(input.Fields, input.ShiftId, ct);
        var (employee, account) = await writer.AddAsync(
            input.Fields,
            input.ShiftId,
            ct,
            basicSalary: input.BasicSalary ?? 0m,
            paymentMethod: input.PaymentMethod
        );
        activity.Record(ActivityAction.Created, employee);
        PendingLink? pending = null;
        if (input.SendInvitation)
        {
            var organization = await guards.OrganizationAsync(ct);
            pending = await links.PrepareAsync(
                employee,
                account,
                TokenPurpose.Invitation,
                organization.Name,
                ct
            );
            activity.Record(ActivityAction.InvitationIssued, employee);
        }
        return new CreatedEmployee(employee.Id, employee.EmployeeNumber, pending);
    }

    public async Task<LinkDelivery?> DeliverInvitationAsync(
        CreatedEmployee employee,
        CancellationToken ct
    ) => employee.Invitation is null ? null : await links.DeliverAsync(employee.Invitation, ct);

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

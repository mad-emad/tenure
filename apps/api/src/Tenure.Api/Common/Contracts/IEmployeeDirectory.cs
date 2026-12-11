using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Common.Contracts;

/// <summary>
/// Person lifecycle for other modules, implemented by People (05-architecture.md §3.4). Each
/// method adds changes to the current unit of work; the caller saves.
/// </summary>
public interface IEmployeeDirectory
{
    /// <summary>Creates the person with their number and first shift (02-rules/people.md); returns the new id and any pending invitation.</summary>
    public Task<CreatedEmployee> CreateEmployeeAsync(NewEmployee input, CancellationToken ct);

    /// <summary>Only after the transaction commits.</summary>
    public Task<LinkDelivery?> DeliverInvitationAsync(
        CreatedEmployee employee,
        CancellationToken ct
    );

    /// <summary>Locks the organization row and throws <c>people.last_admin</c> or <c>people.last_compensation_holder</c> (DM-151).</summary>
    public Task EnsureMayLeaveAsync(Guid employeeId, CancellationToken ct);

    /// <summary>Sets the end date and reason, and deletes the shift changes dated after it (EXIT-23).</summary>
    public Task EndEmploymentAsync(
        Guid employeeId,
        DateOnly lastWorkingDay,
        EmploymentEndReason reason,
        CancellationToken ct
    );
}

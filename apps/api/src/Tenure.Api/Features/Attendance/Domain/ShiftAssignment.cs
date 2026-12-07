using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>
/// The shift a person works from a date. There is no stored end: it ends the day before the
/// person's next assignment starts (03-data-model.md DM-64, DM-65).
/// </summary>
public sealed class ShiftAssignment : ITenantOwned, IAudited
{
    public const int NoteMaxLength = 500;

    private ShiftAssignment() { } // for EF Core

    public ShiftAssignment(Guid employeeId, Guid shiftId, DateOnly startsOn, string note)
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        ShiftId = shiftId;
        StartsOn = startsOn;
        Note = note;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid EmployeeId { get; private set; }
    public Guid ShiftId { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public string Note { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>
    /// SHF-24: the first assignment moves to a new joining date that lies before it, so the
    /// person has a shift from their first day.
    /// </summary>
    public void MoveStart(DateOnly startsOn) => StartsOn = startsOn;

    /// <summary>"Change shift" on a date that already has a change replaces its shift (SHF-22).</summary>
    public void Replace(Guid shiftId, string note)
    {
        ShiftId = shiftId;
        Note = note;
    }
}

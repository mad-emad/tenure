using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>
/// One person's attendance on one organization-local date, created by the day's first punch. Its
/// label and worked time are computed when read, never stored (03-data-model.md DM-50, DM-53).
/// </summary>
public sealed class AttendanceDay : ITenantOwned, IAudited
{
    private AttendanceDay() { } // for EF Core

    public AttendanceDay(Guid employeeId, DateOnly date)
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        Date = date;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid EmployeeId { get; private set; }
    public DateOnly Date { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}

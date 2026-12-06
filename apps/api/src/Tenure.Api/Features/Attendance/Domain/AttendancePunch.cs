using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>
/// One check-in or check-out. Inserted and deleted, never updated; the recorder is
/// <see cref="CreatedBy"/> (03-data-model.md DM-51).
/// </summary>
public sealed class AttendancePunch : ITenantOwned, ICreationStamped
{
    private AttendancePunch() { } // for EF Core

    public AttendancePunch(
        Guid attendanceDayId,
        PunchKind kind,
        DateTimeOffset occurredAt,
        PunchSource source
    )
    {
        Id = Guid.CreateVersion7();
        AttendanceDayId = attendanceDayId;
        Kind = kind;
        OccurredAt = occurredAt;
        Source = source;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid AttendanceDayId { get; private set; }
    public PunchKind Kind { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public PunchSource Source { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
}

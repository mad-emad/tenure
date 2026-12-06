using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>A holiday set that applies to a shift; a link table (03-data-model.md DM-61).</summary>
public sealed class ShiftHolidaySet : ITenantOwned
{
    private ShiftHolidaySet() { } // for EF Core

    public ShiftHolidaySet(Guid shiftId, Guid holidaySetId, DateTimeOffset createdAt)
    {
        ShiftId = shiftId;
        HolidaySetId = holidaySetId;
        CreatedAt = createdAt;
    }

    public Guid ShiftId { get; private set; }
    public Guid HolidaySetId { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public DateTimeOffset CreatedAt { get; private set; }
}

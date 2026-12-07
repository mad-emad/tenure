using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>The Attendance module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class AttendanceSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/attendance-days"] = typeof(Employee),
            ["/api/v1/attendance-corrections"] = typeof(AttendanceCorrection),
            ["/api/v1/shifts"] = typeof(Shift),
            ["/api/v1/shift-assignments"] = typeof(ShiftAssignment),
            ["/api/v1/holiday-sets"] = typeof(HolidaySet),
        };

    // employeeIds is declared by Organization's map (ORG-22); departmentId and companyId are
    // shared words: if another module lists them too, one entry stays (No_key_is_in_two_maps).
    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["shiftId"] = typeof(Shift),
            ["shiftIds"] = typeof(Shift),
            ["holidaySetIds"] = typeof(HolidaySet),
            ["departmentId"] = typeof(Department),
            ["companyId"] = typeof(Company),
        };
}

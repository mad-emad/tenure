using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Attendance.AttendanceCorrections;
using Tenure.Api.Features.Attendance.AttendanceDays;
using Tenure.Api.Features.Attendance.CheckIns;
using Tenure.Api.Features.Attendance.HolidaySets;
using Tenure.Api.Features.Attendance.ShiftAssignments;
using Tenure.Api.Features.Attendance.Shifts;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// The Attendance module's services and route groups: the only place its routes are composed
/// (05-architecture.md API-05, API-56).
/// </summary>
public sealed class AttendanceEndpoints : IEndpointGroup
{
    private const string Tag = "attendance";

    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<IWorkCalendar, WorkCalendar>();
        services.AddScoped<IDailyAttendance, DailyAttendance>();
        services.AddScoped<IProvisioningStep, ProvisioningStep>();
        services.AddScoped<WaitingSteps>();
        services.AddScoped<IWaitingSteps>(sp => sp.GetRequiredService<WaitingSteps>());
        services.AddScoped<IDailyTask, AttendanceDailyTask>();
        services.AddScoped<IDemoSeed, AttendanceDemoSeed>();
        services.AddScoped<IDemoSeed, AttendanceRecordsDemoSeed>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        MapAttendance(app);
        MapCorrections(app);
        MapShifts(app);
    }

    private static void MapAttendance(IEndpointRouteBuilder app)
    {
        var checkIns = app.MapApiGroup("me/check-ins", Tag);
        RecordCheckIn.Map(checkIns);

        var me = app.MapApiGroup("me/attendance", Tag);
        GetMyAttendance.Map(me);
        GetMyShift.Map(me);

        var days = app.MapApiGroup("attendance-days", Tag);
        ListAttendanceDays.Map(days);
        GetPersonAttendance.Map(days);
        EditAttendanceDay.Map(days);
        MarkFullDay.Map(days);

        var teamDays = app.MapApiGroup("team/attendance-days", Tag);
        ListTeamAttendanceDays.Map(teamDays);
    }

    private static void MapCorrections(IEndpointRouteBuilder app)
    {
        var myCorrections = app.MapApiGroup("me/attendance-corrections", Tag);
        ListMyAttendanceCorrections.Map(myCorrections);
        FileAttendanceCorrection.Map(myCorrections);

        var teamCorrections = app.MapApiGroup("team/attendance-corrections", Tag);
        ListTeamAttendanceCorrections.Map(teamCorrections);

        var corrections = app.MapApiGroup("attendance-corrections", Tag);
        ListAttendanceCorrections.Map(corrections);
        GetAttendanceCorrection.Map(corrections);
        ApproveAttendanceCorrection.Map(corrections);
        RejectAttendanceCorrection.Map(corrections);
        WithdrawAttendanceCorrection.Map(corrections);
    }

    private static void MapShifts(IEndpointRouteBuilder app)
    {
        var shifts = app.MapApiGroup("shifts", Tag);
        ListShifts.Map(shifts);
        ListShiftOptions.Map(shifts);
        GetShift.Map(shifts);
        CreateShift.Map(shifts);
        UpdateShift.Map(shifts);
        DeleteShift.Map(shifts);

        var assignments = app.MapApiGroup("shift-assignments", Tag);
        ListShiftAssignments.Map(assignments);
        ChangeShift.Map(assignments);
        DeleteShiftAssignment.Map(assignments);

        var holidaySets = app.MapApiGroup("holiday-sets", Tag);
        ListHolidaySets.Map(holidaySets);
        ListHolidaySetOptions.Map(holidaySets);
        GetHolidaySet.Map(holidaySets);
        CreateHolidaySet.Map(holidaySets);
        UpdateHolidaySet.Map(holidaySets);
        DeleteHolidaySet.Map(holidaySets);
    }
}

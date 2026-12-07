using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Attendance;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.Attendance.AttendanceBuilders;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>Runs Attendance's daily task inside one test organization (API-40).</summary>
public static class AttendanceTasks
{
    public static async Task RunDailyAsync(TestOrganization organization, CancellationToken ct)
    {
        await using var scope = organization.Api.Services.CreateAsyncScope();
        using var entered = scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organization.Id);
        var task = scope
            .ServiceProvider.GetServices<IDailyTask>()
            .OfType<AttendanceDailyTask>()
            .Single();
        await task.RunAsync(organization.Id, organization.Today, ct);
    }

    public static async Task<T> WithServiceAsync<T, TService>(
        TestOrganization organization,
        Func<TService, Task<T>> use
    )
        where TService : notnull
    {
        await using var scope = organization.Api.Services.CreateAsyncScope();
        using var entered = scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organization.Id);
        return await use(scope.ServiceProvider.GetRequiredService<TService>());
    }
}

/// <summary>
/// What Attendance gives other modules: the working calendar Leave counts days with
/// (05-architecture.md §3.4), the "Standard" shift of a new organization (SEC-33) and the
/// automatic approval of orphaned corrections (X-47).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class AttendanceContractsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "SEC-33")]
    public async Task A_new_organization_has_the_standard_shift_and_its_first_admin_works_it()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);

        var shift = await org.ReadAsync(db => db.Set<Shift>().SingleAsync(Ct));
        var assignment = await org.ReadAsync(db => db.Set<ShiftAssignment>().SingleAsync(Ct));

        Assert.Equal(
            ("Standard", new TimeOnly(9, 0), new TimeOnly(17, 0), 480, 240, 0),
            (
                shift.Name,
                shift.StartTime,
                shift.EndTime,
                shift.FullDayMinutes,
                shift.HalfDayMinutes,
                shift.ShortfallAllowanceMinutes
            )
        );
        Assert.Equal([1, 2, 3, 4, 5], shift.WorkingDays);
        Assert.Equal(
            (org.Admin.Id, shift.Id, org.Today),
            (assignment.EmployeeId, assignment.ShiftId, assignment.StartsOn)
        );
    }

    [Fact]
    [Trait("Req", "SHF-21")]
    public async Task The_work_calendar_follows_shift_changes_holidays_and_the_weekend()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sundayToThursday = await org.AddShiftAsync(
            "Sun-Thu",
            "08:00",
            "16:00",
            Ct,
            [0, 1, 2, 3, 4]
        );
        var sam = await org.AddStaffAsync(Ct);
        // Friday 5 March onwards: Sunday to Thursday.
        await org.AssignShiftAsync(sam, sundayToThursday, new DateOnly(2027, 3, 5), Ct);
        var holiday = await org.AddHolidayAsync(sundayToThursday, Monday, "Founders' Day", Ct);

        var days = await AttendanceTasks.WithServiceAsync<IReadOnlyList<WorkDay>, IWorkCalendar>(
            org,
            c => c.GetDaysAsync(sam.Id, new DateOnly(2027, 3, 4), Tuesday, Ct)
        );
        var empty = await AttendanceTasks.WithServiceAsync<IReadOnlyList<WorkDay>, IWorkCalendar>(
            org,
            c => c.GetDaysAsync(sam.Id, Tuesday, Monday, Ct)
        );

        Assert.Equal(
            [
                new WorkDay(new DateOnly(2027, 3, 4), WorkDayKind.Working, null),
                new WorkDay(new DateOnly(2027, 3, 5), WorkDayKind.Weekend, null),
                new WorkDay(new DateOnly(2027, 3, 6), WorkDayKind.Weekend, null),
                new WorkDay(new DateOnly(2027, 3, 7), WorkDayKind.Working, null),
                new WorkDay(Monday, WorkDayKind.Holiday, holiday),
                new WorkDay(Tuesday, WorkDayKind.Working, null),
            ],
            days
        );
        Assert.Empty(empty);
    }

    [Fact]
    [Trait("Req", "SHF-21")]
    public async Task Dates_before_the_first_shift_are_not_working_days()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, joiningDate: Joined);
        await org.AssignShiftAsync(sam, await org.StandardShiftIdAsync(), Tuesday, Ct);

        var days = await AttendanceTasks.WithServiceAsync<IReadOnlyList<WorkDay>, IWorkCalendar>(
            org,
            c => c.GetDaysAsync(sam.Id, Monday, Tuesday, Ct)
        );

        Assert.Equal([WorkDayKind.Weekend, WorkDayKind.Working], days.Select(d => d.Kind));
    }
}

using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.HolidaySets;
using Tenure.Api.Features.Attendance.ShiftAssignments;
using Tenure.Api.Features.Attendance.Shifts;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.Attendance.AttendanceBuilders;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>
/// Shifts, holiday sets and shift changes, all the Admin's (02-rules/shifts-and-holidays.md
/// SHF-01 to SHF-33). Who may call each endpoint is proven by the permission matrix.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class ShiftsEndpointsTests(TestHost host)
{
    private const string Shifts = "/api/v1/shifts";
    private const string HolidaySets = "/api/v1/holiday-sets";
    private const string Assignments = "/api/v1/shift-assignments";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "SHF-01")]
    public async Task An_admin_creates_and_edits_a_shift_with_its_holiday_sets()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var set = await PostAsync(
            admin,
            HolidaySets,
            new { name = "Lisbon office", payMultiplier = 2m }
        );
        var setId = (await ReadAsync<HolidaySetResponse>(set, HttpStatusCode.Created)).Id;

        using var created = await PostAsync(admin, Shifts, Night(" Night ", [setId]));
        var shift = await ReadAsync<ShiftResponse>(created, HttpStatusCode.Created);
        using var updated = await PutAsync(admin, $"{Shifts}/{shift.Id}", Night("Late night", []));
        var changed = await ReadAsync<ShiftResponse>(updated, HttpStatusCode.OK);

        Assert.Equal(
            ("Night", new TimeOnly(22, 0), new TimeOnly(6, 0), 15),
            (shift.Name, shift.StartTime, shift.EndTime, shift.ShortfallAllowanceMinutes)
        );
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Tuesday], shift.WorkingDays);
        Assert.Equal([setId], shift.HolidaySetIds);
        Assert.Equal(("Late night", 0), (changed.Name, changed.HolidaySetIds.Count));
        Assert.Equal($"{Shifts}/{shift.Id}", created.Headers.Location?.OriginalString);
        Assert.Equal(["shift.created", "shift.updated"], await org.ActionsAsync(shift.Id));
        var list = await GetAsync<PagedResponse<ListShifts.Item>>(admin, $"{Shifts}?sort=name");
        Assert.Equal(["Late night", "Standard"], list.Items.Select(i => i.Name).ToList());
    }

    [Fact]
    [Trait("Req", "SHF-02")]
    public async Task A_shift_is_refused_when_its_name_is_taken_or_its_hours_do_not_add_up()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var taken = await PostAsync(admin, Shifts, Night("standard", []));
        var conflict = await Problems.AssertAsync(
            taken,
            HttpStatusCode.Conflict,
            "common.conflict"
        );
        Assert.Equal("name", conflict.GetProperty("field").GetString());
        using var sameTimes = await PostAsync(admin, Shifts, Night("Flat", [], end: "22:00"));
        await Problems.AssertAsync(
            sameTimes,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        using var halfTooLong = await PostAsync(admin, Shifts, Night("Odd", [], half: 500));
        await Problems.AssertAsync(
            halfTooLong,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
    }

    [Fact]
    [Trait("Req", "SHF-04")]
    public async Task A_shift_or_holiday_set_in_use_is_not_deleted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var standard = await org.StandardShiftIdAsync();
        var unused = await org.AddShiftAsync("Spare", "10:00", "18:00", Ct);
        await org.AddHolidayAsync(standard, Monday, "Founders' Day", Ct);
        var setId = await org.ReadAsync(db =>
            db.Set<Tenure.Api.Features.Attendance.Domain.HolidaySet>()
                .Select(s => s.Id)
                .SingleAsync(Ct)
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var shiftInUse = await admin.DeleteAsync($"{Shifts}/{standard}", Ct);
        await Problems.AssertAsync(shiftInUse, HttpStatusCode.Conflict, "common.in_use");
        using var setInUse = await admin.DeleteAsync($"{HolidaySets}/{setId}", Ct);
        await Problems.AssertAsync(setInUse, HttpStatusCode.Conflict, "common.in_use");
        using var deleted = await admin.DeleteAsync($"{Shifts}/{unused}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    [Trait("Req", "SHF-30")]
    public async Task A_holiday_set_keeps_its_dates_once_and_edits_them_in_place()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var standard = await org.StandardShiftIdAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var twice = await PostAsync(
            admin,
            HolidaySets,
            Set("Twice", [(Monday, "One"), (Monday, "Two")], [])
        );
        await Problems.AssertAsync(twice, HttpStatusCode.BadRequest, "common.validation_failed");
        using var created = await PostAsync(
            admin,
            HolidaySets,
            Set(
                "Company holidays",
                [(Monday, "Founders' Day"), (Tuesday, "Spring Day")],
                [standard]
            )
        );
        var set = await ReadAsync<HolidaySetResponse>(created, HttpStatusCode.Created);
        using var updated = await PutAsync(
            admin,
            $"{HolidaySets}/{set.Id}",
            Set("Company holidays", [(Monday, "Founders Day")], [standard])
        );
        var changed = await ReadAsync<HolidaySetResponse>(updated, HttpStatusCode.OK);

        Assert.Equal([standard], set.ShiftIds);
        Assert.Equal(set.Holidays[0].Id, Assert.Single(changed.Holidays).Id);
        Assert.Equal("Founders Day", changed.Holidays[0].Name);
    }

    [Fact]
    [Trait("Req", "SHF-20")]
    public async Task A_shift_change_starts_a_new_period_and_the_earliest_one_stays()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddStaffAsync(Ct);
        var night = await org.AddShiftAsync("Night", "22:00", "06:00", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var changed = await PostAsync(
            admin,
            Assignments,
            new
            {
                shiftId = night,
                startsOn = Tuesday,
                employeeIds = new[] { sam.Id },
                note = "Joins the night team",
            }
        );
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var history = await GetAsync<List<ShiftPeriodResponse>>(
            admin,
            $"{Assignments}?employeeId={sam.Id}"
        );

        Assert.Equal(
            [("Standard", Joined, (DateOnly?)Monday, false), ("Night", Tuesday, null, true)],
            history.Select(p => (p.ShiftName, p.StartsOn, p.EndsOn, p.IsCurrent))
        );
        Assert.Equal(
            [sam.Id],
            await org.ReadAsync(db =>
                db.Set<Notification>()
                    .Where(n => n.Type == NotificationKind.ShiftAssigned)
                    .Select(n => n.RecipientId)
                    .ToListAsync(Ct)
            )
        );
        using var earliest = await admin.DeleteAsync($"{Assignments}/{history[0].Id}", Ct);
        await Problems.AssertAsync(
            earliest,
            HttpStatusCode.UnprocessableEntity,
            "attendance.no_shift"
        );
        using var undone = await admin.DeleteAsync($"{Assignments}/{history[1].Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, undone.StatusCode);
        var after = await GetAsync<List<ShiftPeriodResponse>>(
            admin,
            $"{Assignments}?employeeId={sam.Id}"
        );
        Assert.Equal(["Standard"], after.Select(p => p.ShiftName).ToList());
    }

    [Fact]
    [Trait("Req", "SHF-22")]
    public async Task A_change_for_a_company_reaches_its_current_people_and_not_before_they_joined()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddStaffAsync(Ct);
        var night = await org.AddShiftAsync("Night", "22:00", "06:00", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var early = await PostAsync(
            admin,
            Assignments,
            new
            {
                shiftId = night,
                startsOn = Monday,
                companyId = org.CompanyId,
            }
        );
        await Problems.AssertAsync(
            early,
            HttpStatusCode.UnprocessableEntity,
            "attendance.outside_employment"
        );
        using var nobody = await PostAsync(
            admin,
            Assignments,
            new { shiftId = night, startsOn = org.Today }
        );
        await Problems.AssertAsync(nobody, HttpStatusCode.BadRequest, "common.validation_failed");
        using var changed = await PostAsync(
            admin,
            Assignments,
            new
            {
                shiftId = night,
                startsOn = org.Today,
                companyId = org.CompanyId,
            }
        );
        var result = await ReadAsync<ChangeShift.Response>(changed, HttpStatusCode.OK);

        Assert.Equal(new[] { org.Admin.Id, sam.Id }.Order(), result.EmployeeIds.Order());
    }

    private static object Night(
        string name,
        Guid[] holidaySetIds,
        string end = "06:00",
        int half = 240
    ) =>
        new
        {
            name,
            color = "violet",
            startTime = new TimeOnly(22, 0),
            endTime = TimeOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture),
            fullDayMinutes = 480,
            halfDayMinutes = half,
            shortfallAllowanceMinutes = 15,
            workingDays = new[] { "monday", "tuesday" },
            holidaySetIds,
        };

    private static object Set(
        string name,
        (DateOnly Date, string Name)[] holidays,
        Guid[] shiftIds
    ) =>
        new
        {
            name,
            payMultiplier = 1.5m,
            holidays = holidays.Select(h => new { date = h.Date, name = h.Name }),
            shiftIds,
        };
}

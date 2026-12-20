using System.Net;
using Tenure.Api.Features.Attendance;
using Tenure.Api.Features.Attendance.AttendanceDays;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.Attendance.AttendanceBuilders;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>
/// Reading a person's days and summary, the Admin's edit of a day and "mark full day"
/// (02-rules/attendance.md ATT-20 to ATT-43, ATT-60 to ATT-63). Who may call each endpoint is
/// proven by the permission matrix (<see cref="AttendanceAccessMatrix"/>).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class AttendanceDaysEndpointsTests(TestHost host)
{
    private const string Days = "/api/v1/attendance-days";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Range => $"from={Monday:yyyy-MM-dd}&to={Tuesday:yyyy-MM-dd}";

    [Fact]
    [Trait("Req", "ATT-62")]
    public async Task The_manager_reads_a_report_s_days_and_only_an_admin_may_edit_them()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var morgan = await org.AddStaffAsync(Ct, "Morgan Manager");
        var riley = await org.AddStaffAsync(Ct, "Riley Report", manager: morgan);
        await org.AddPunchesAsync(riley, Monday, "09:00-17:00", Ct);
        using var manager = await AuthedClient.ForAsync(morgan, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var self = await AuthedClient.ForAsync(riley, Ct);

        var seen = await GetAsync<GetPersonAttendance.Response>(
            manager,
            $"{Days}/{riley.Id}?{Range}"
        );
        var byAdmin = await GetAsync<GetPersonAttendance.Response>(
            admin,
            $"{Days}/{riley.Id}?{Range}"
        );
        var bySelf = await GetAsync<GetPersonAttendance.Response>(
            self,
            $"{Days}/{riley.Id}?{Range}"
        );

        Assert.Equal(
            [(Tuesday, AttendanceStatus.Absent), (Monday, AttendanceStatus.Present)],
            seen.Days.Select(d => (d.Date, d.Status))
        );
        Assert.Equal(
            (1m, 2m, 50.0m),
            (seen.Summary.Attended, seen.Summary.Expected, seen.Summary.Percentage!.Value)
        );
        Assert.Equal("Standard", seen.Shift!.Name);
        Assert.Equal((false, true, false), (seen.Can.Edit, byAdmin.Can.Edit, bySelf.Can.Edit));
        using var stranger = await AuthedClient.ForAsync(
            await org.AddStaffAsync(Ct, "Sky Stranger"),
            Ct
        );
        using var refused = await stranger.GetAsync($"{Days}/{riley.Id}", Ct);
        await Problems.AssertAsync(refused, HttpStatusCode.Forbidden, "common.forbidden");
    }

    [Fact]
    [Trait("Req", "ATT-24")]
    public async Task A_holiday_and_a_leave_day_carry_their_labels()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddStaffAsync(Ct);
        await org.AddHolidayAsync(await org.StandardShiftIdAsync(), Monday, "Founders' Day", Ct);
        await org.AddApprovedLeaveAsync(sam, Tuesday, Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);

        var mine = await GetAsync<Tenure.Api.Features.Attendance.CheckIns.GetMyAttendance.Response>(
            client,
            $"/api/v1/me/attendance?{Range}"
        );

        Assert.Equal(
            [(Tuesday, AttendanceStatus.Leave), (Monday, AttendanceStatus.Holiday)],
            mine.Days.Select(d => (d.Date, d.Status))
        );
        Assert.Equal(new HolidayLabel("Founders' Day", 2m), mine.Days[1].Holiday);
        Assert.Null(mine.Summary.Percentage);
    }

    [Fact]
    [Trait("Req", "ATT-40")]
    public async Task An_admin_replaces_a_day_s_punches_and_unchanged_ones_keep_their_source()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddStaffAsync(Ct);
        await org.AddPunchesAsync(sam, Monday, "09:00-16:00", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var edited = await PutAsync(
            admin,
            $"{Days}/{sam.Id}/{Monday:yyyy-MM-dd}",
            new
            {
                punches = new[]
                {
                    Punch("checkIn", Monday, "09:00"),
                    Punch("checkOut", Monday, "17:30"),
                },
                reason = "Stayed for the release",
            }
        );
        var day = await ReadAsync<DayResponse>(edited, HttpStatusCode.OK);

        Assert.Equal((AttendanceStatus.Present, 510), (day.Status, day.WorkedMinutes));
        Assert.Equal([PunchSource.Self, PunchSource.Admin], day.Punches.Select(p => p.Source));
        var dayId = await org.ReadAsync(db =>
            Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.SingleAsync(
                db.Set<AttendanceDay>().Where(d => d.EmployeeId == sam.Id).Select(d => d.Id),
                Ct
            )
        );
        Assert.Equal(["attendance-day.updated"], await org.ActionsAsync(dayId));

        using var cleared = await PutAsync(
            admin,
            $"{Days}/{sam.Id}/{Monday:yyyy-MM-dd}",
            new { punches = Array.Empty<object>(), reason = "Was not in" }
        );
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Empty(await org.PunchesAsync(sam, Monday));
    }

    [Fact]
    [Trait("Req", "ATT-40")]
    public async Task A_punch_left_as_it_was_keeps_its_seconds_and_source()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddStaffAsync(Ct);
        await org.AddPunchesAsync(sam, Monday, "08:58:21-17:31:05", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        // The form sends the times to the minute, as it shows them.
        using var edited = await PutAsync(
            admin,
            $"{Days}/{sam.Id}/{Monday:yyyy-MM-dd}",
            new
            {
                punches = new[]
                {
                    Punch("checkIn", Monday, "08:58"),
                    Punch("checkOut", Monday, "18:00"),
                },
                reason = "Left after the review",
            }
        );

        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        Assert.Equal(
            [
                (PunchKind.CheckIn, At(Monday, "08:58:21"), PunchSource.Self),
                (PunchKind.CheckOut, At(Monday, "18:00"), PunchSource.Admin),
            ],
            await org.PunchesAsync(sam, Monday)
        );
    }

    [Fact]
    [Trait("Req", "ATT-40")]
    public async Task An_admin_edit_is_refused_when_the_day_would_break_a_rule()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddStaffAsync(Ct);
        var away = await org.AddStaffAsync(Ct, "Lee Leave");
        await org.AddApprovedLeaveAsync(away, Monday, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        const HttpStatusCode Rule = HttpStatusCode.UnprocessableEntity;
        var thursday = Monday.AddDays(3);
        (TestPerson, DateOnly, object[], HttpStatusCode, string)[] cases =
        [
            (
                sam,
                Monday,
                [Punch("checkOut", Monday, "09:00")],
                Rule,
                "attendance.invalid_sequence"
            ),
            (
                sam,
                Monday,
                [In(Monday, "10:00"), In(Monday, "11:00")],
                Rule,
                "attendance.invalid_sequence"
            ),
            (sam, Monday, [In(Tuesday, "10:00")], Rule, "attendance.punch_outside_work_date"),
            (sam, thursday, [In(thursday, "09:00")], Rule, "attendance.punch_in_future"),
            (away, Monday, [In(Monday, "09:00")], HttpStatusCode.Conflict, "attendance.leave_day"),
            (org.Admin, Monday, [], HttpStatusCode.Forbidden, "people.self_change"),
        ];

        foreach (var (person, date, punches, status, code) in cases)
        {
            using var response = await PutAsync(
                admin,
                $"{Days}/{person.Id}/{date:yyyy-MM-dd}",
                new { punches, reason = "Fixing the day" }
            );
            await Problems.AssertAsync(response, status, code);
        }

        Assert.Empty(await org.PunchesAsync(sam, Monday));
    }

    [Fact]
    [Trait("Req", "ATT-42")]
    public async Task Mark_full_day_writes_eligible_people_and_says_why_others_are_skipped()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var ana = await org.AddStaffAsync(Ct, "Ana Day");
        var ben = await org.AddStaffAsync(Ct, "Ben Busy");
        var chen = await org.AddStaffAsync(Ct, "Chen Leave");
        var dee = await org.AddPersonAsync(Ct, "Dee Noshift", joiningDate: Joined);
        await org.AddPunchesAsync(ben, Monday, "10:00-12:00", Ct);
        await org.AddApprovedLeaveAsync(chen, Monday, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var marked = await PostAsync(
            admin,
            $"{Days}/mark-full-day",
            new
            {
                date = Monday,
                employeeIds = new[] { ana.Id, ben.Id, chen.Id, dee.Id, org.Admin.Id },
            }
        );
        var result = await ReadAsync<MarkFullDay.Response>(marked, HttpStatusCode.OK);

        Assert.Equal(
            [
                ("Ada Admin", (FullDaySkipReason?)FullDaySkipReason.Self),
                ("Ana Day", null),
                ("Ben Busy", FullDaySkipReason.HasPunches),
                ("Chen Leave", FullDaySkipReason.Leave),
                ("Dee Noshift", FullDaySkipReason.NoShift),
            ],
            result.Results.Select(r => (r.Name, r.Skipped))
        );
        Assert.Equal(
            [
                (PunchKind.CheckIn, At(Monday, "09:00"), PunchSource.FullDay),
                (PunchKind.CheckOut, At(Monday, "17:00"), PunchSource.FullDay),
            ],
            await org.PunchesAsync(ana, Monday)
        );
    }

    [Fact]
    [Trait("Req", "ATT-42")]
    public async Task Mark_full_day_replaces_existing_punches_only_when_asked_and_never_ahead()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var ben = await org.AddStaffAsync(Ct, "Ben Busy");
        await org.AddPunchesAsync(ben, Monday, "10:00-12:00", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var replaced = await PostAsync(
            admin,
            $"{Days}/mark-full-day",
            new
            {
                date = Monday,
                employeeIds = new[] { ben.Id },
                replaceExisting = true,
            }
        );

        var result = await ReadAsync<MarkFullDay.Response>(replaced, HttpStatusCode.OK);
        Assert.True(Assert.Single(result.Results).Marked);
        Assert.Equal(
            [PunchSource.FullDay, PunchSource.FullDay],
            (await org.PunchesAsync(ben, Monday)).Select(p => p.Source)
        );
        using var future = await PostAsync(
            admin,
            $"{Days}/mark-full-day",
            new { date = Monday.AddDays(3), employeeIds = new[] { ben.Id } }
        );
        await Problems.AssertAsync(future, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Fact]
    [Trait("Req", "ATT-63")]
    public async Task The_admin_report_lists_everyone_and_the_team_list_only_direct_reports()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var morgan = await org.AddStaffAsync(Ct, "Morgan Manager");
        var riley = await org.AddStaffAsync(Ct, "Riley Report", manager: morgan);
        await org.AddStaffAsync(Ct, "Sky Stranger");
        await org.AddPunchesAsync(riley, Monday, "09:00-17:00", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var manager = await AuthedClient.ForAsync(morgan, Ct);

        var all = await GetAsync<ListAttendanceDays.Response>(admin, $"{Days}?{Range}");
        var searched = await GetAsync<ListAttendanceDays.Response>(
            admin,
            $"{Days}?{Range}&q=riley"
        );
        var team = await GetAsync<ListTeamAttendanceDays.Response>(
            manager,
            $"/api/v1/team/attendance-days?{Range}"
        );

        // Ada joined on the day the organization was made, after the range.
        Assert.Equal(
            ["Morgan Manager", "Riley Report", "Sky Stranger"],
            all.Items.Select(i => i.Name).ToList()
        );
        var found = Assert.Single(searched.Items);
        Assert.Equal(
            ("Riley Report", 1, 1),
            (found.Name, found.Summary.Present, found.Summary.Absent)
        );
        var report = Assert.Single(team.Items);
        Assert.Equal(riley.Id, report.EmployeeId);
        Assert.Equal(
            Tenure.Api.Features.Attendance.CheckIns.TodayState.NotCheckedIn,
            report.Today.State
        );
    }

    [Fact]
    [Trait("Req", "ATT-60")]
    public async Task A_range_after_today_answers_an_empty_result_on_both_lists()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var morgan = await org.AddStaffAsync(Ct, "Morgan Manager");
        var riley = await org.AddStaffAsync(Ct, "Riley Report", manager: morgan);
        await org.AddPunchesAsync(riley, Monday, "09:00-17:00", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var manager = await AuthedClient.ForAsync(morgan, Ct);
        var future =
            $"from={org.Today.AddDays(5):yyyy-MM-dd}&to={org.Today.AddDays(10):yyyy-MM-dd}";

        var all = await GetAsync<ListAttendanceDays.Response>(admin, $"{Days}?{future}");
        var team = await GetAsync<ListTeamAttendanceDays.Response>(
            manager,
            $"/api/v1/team/attendance-days?{future}"
        );

        // Nobody's employment overlaps an empty range (ATT-63).
        Assert.Equal(0, all.Total);
        Assert.Empty(all.Items);
        // The team list still names each report with today's state, and counts nothing (ATT-62).
        var report = Assert.Single(team.Items);
        Assert.Equal(riley.Id, report.EmployeeId);
        Assert.True(report.From > report.To);
        Assert.Equal(AttendanceSummary.Empty, report.Summary);
    }

    private static object In(DateOnly date, string time) => Punch("checkIn", date, time);

    private static object Punch(string kind, DateOnly date, string time) =>
        new
        {
            kind,
            date,
            time = TimeOnly.Parse(time, System.Globalization.CultureInfo.InvariantCulture),
        };
}

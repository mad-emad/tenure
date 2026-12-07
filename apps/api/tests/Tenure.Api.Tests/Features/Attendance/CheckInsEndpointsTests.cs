using System.Net;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Features.Attendance;
using Tenure.Api.Features.Attendance.CheckIns;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.Attendance.AttendanceBuilders;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>
/// Checking in and out on the server clock (02-rules/attendance.md ATT-01 to ATT-12). Each test
/// runs its own API on the shared database with its own clock, because these tests move time.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class CheckInsEndpointsTests
{
    private const string CheckIns = "/api/v1/me/check-ins";
    private const string MyAttendance = "/api/v1/me/attendance";

    // Monday 2027-03-08, 08:58 in New York (UTC-5).
    private static readonly DateTimeOffset MondayMorning = new(
        2027,
        3,
        8,
        13,
        58,
        0,
        TimeSpan.Zero
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ATT-01")]
    public async Task A_person_checks_in_and_out_and_the_day_shows_the_worked_time()
    {
        await using var api = await StartAsync(MondayMorning);
        var org = await TestOrganization.CreateAsync(api, Ct);
        var sam = await org.AddStaffAsync(Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);

        using var checkIn = await PostAsync(client, CheckIns, new { kind = "checkIn" });
        var afterIn = await ReadAsync<TodayResponse>(checkIn, HttpStatusCode.Created);
        api.Clock.Advance(TimeSpan.FromMinutes(485));
        using var later = await AuthedClient.ForAsync(sam, Ct);
        using var checkOut = await PostAsync(later, CheckIns, new { kind = "checkOut" });
        var afterOut = await ReadAsync<TodayResponse>(checkOut, HttpStatusCode.Created);

        Assert.Equal(
            (Monday, TodayState.CheckedIn, NextAction.CheckOut),
            (afterIn.WorkDate, afterIn.State, afterIn.NextAction)
        );
        Assert.Equal(
            (TodayState.CheckedOut, NextAction.CheckIn, 485),
            (afterOut.State, afterOut.NextAction, afterOut.WorkedMinutes)
        );
        Assert.Equal(
            [new TimeOnly(8, 58), new TimeOnly(17, 3)],
            afterOut.Punches.Select(p => p.LocalTime)
        );
        Assert.All(afterOut.Punches, p => Assert.Equal(PunchSource.Self, p.Source));
        var day = await org.ReadAsync(db =>
            Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.SingleAsync(
                db.Set<AttendanceDay>().Where(d => d.EmployeeId == sam.Id),
                Ct
            )
        );
        Assert.Equal(
            ["attendance-day.checked-in", "attendance-day.checked-out"],
            await org.ActionsAsync(day.Id)
        );
    }

    [Fact]
    [Trait("Req", "ATT-03")]
    public async Task Checking_in_twice_or_out_without_a_check_in_is_refused()
    {
        await using var api = await StartAsync(MondayMorning);
        var org = await TestOrganization.CreateAsync(api, Ct);
        using var client = await AuthedClient.ForAsync(await org.AddStaffAsync(Ct), Ct);

        using var outFirst = await PostAsync(client, CheckIns, new { kind = "checkOut" });
        await Problems.AssertAsync(outFirst, HttpStatusCode.Conflict, "attendance.not_checked_in");
        using var checkIn = await PostAsync(client, CheckIns, new { kind = "checkIn" });
        Assert.Equal(HttpStatusCode.Created, checkIn.StatusCode);
        using var again = await PostAsync(client, CheckIns, new { kind = "checkIn" });
        await Problems.AssertAsync(again, HttpStatusCode.Conflict, "attendance.already_checked_in");
        using var missing = await PostAsync(client, CheckIns, new { kind = (string?)null });
        await Problems.AssertAsync(missing, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Fact]
    [Trait("Req", "ATT-02")]
    public async Task No_check_in_outside_employment_without_a_shift_or_on_full_day_leave()
    {
        await using var api = await StartAsync(MondayMorning);
        var org = await TestOrganization.CreateAsync(api, Ct);
        var future = await org.AddPersonAsync(Ct, "Finn Future", joiningDate: Monday.AddDays(1));
        var unassigned = await org.AddPersonAsync(Ct, "Nora Noshift", joiningDate: Joined);
        var away = await org.AddStaffAsync(Ct, "Lee Leave");
        var halfAway = await org.AddStaffAsync(Ct, "Hal Half");
        await org.AddApprovedLeaveAsync(away, Monday, Ct);
        await org.AddApprovedLeaveAsync(halfAway, Monday, Ct, DayHalf.Afternoon);

        async Task<HttpResponseMessage> CheckInAsync(TestPerson person)
        {
            using var client = await AuthedClient.ForAsync(person, Ct);
            return await PostAsync(client, CheckIns, new { kind = "checkIn" });
        }

        using var notYet = await CheckInAsync(future);
        await Problems.AssertAsync(
            notYet,
            HttpStatusCode.UnprocessableEntity,
            "attendance.outside_employment"
        );
        using var noShift = await CheckInAsync(unassigned);
        await Problems.AssertAsync(
            noShift,
            HttpStatusCode.UnprocessableEntity,
            "attendance.no_shift"
        );
        using var onLeave = await CheckInAsync(away);
        await Problems.AssertAsync(onLeave, HttpStatusCode.Conflict, "attendance.leave_day");
        // A half-day leave leaves the other half to work (ATT-27).
        using var half = await CheckInAsync(halfAway);
        Assert.Equal(HttpStatusCode.Created, half.StatusCode);
    }

    [Fact]
    [Trait("Req", "SHF-10")]
    public async Task An_overnight_check_out_after_midnight_belongs_to_the_shift_start_date()
    {
        // Monday 21:55 in New York.
        await using var api = await StartAsync(
            new DateTimeOffset(2027, 3, 9, 2, 55, 0, TimeSpan.Zero)
        );
        var org = await TestOrganization.CreateAsync(api, Ct);
        var night = await org.AddShiftAsync("Night", "22:00", "06:00", Ct);
        var ben = await org.AddStaffAsync(Ct, "Ben Night", shiftId: night);
        using var client = await AuthedClient.ForAsync(ben, Ct);

        using var checkIn = await PostAsync(client, CheckIns, new { kind = "checkIn" });
        Assert.Equal(HttpStatusCode.Created, checkIn.StatusCode);
        api.Clock.Advance(TimeSpan.FromMinutes(488));
        using var later = await AuthedClient.ForAsync(ben, Ct);
        using var checkOut = await PostAsync(later, CheckIns, new { kind = "checkOut" });
        var today = await ReadAsync<TodayResponse>(checkOut, HttpStatusCode.Created);

        Assert.Equal((Monday, 488), (today.WorkDate, today.WorkedMinutes));
        Assert.Equal([Monday, Tuesday], today.Punches.Select(p => p.LocalDate));
        var mine = await GetAsync<GetMyAttendance.Response>(
            later,
            $"{MyAttendance}?from={Monday:yyyy-MM-dd}&to={Monday:yyyy-MM-dd}"
        );
        var monday = Assert.Single(mine.Days);
        Assert.Equal(
            (Monday, AttendanceStatus.Present, 488),
            (monday.Date, monday.Status, monday.WorkedMinutes)
        );
    }

    [Fact]
    [Trait("Req", "ATT-22")]
    public async Task A_forgotten_check_out_makes_the_day_incomplete_once_the_next_work_date_starts()
    {
        await using var api = await StartAsync(MondayMorning);
        var org = await TestOrganization.CreateAsync(api, Ct);
        var sam = await org.AddStaffAsync(Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);
        using var checkIn = await PostAsync(client, CheckIns, new { kind = "checkIn" });
        Assert.Equal(HttpStatusCode.Created, checkIn.StatusCode);

        var sameDay = await GetAsync<GetMyAttendance.Response>(client, MyAttendance);
        api.Clock.Advance(TimeSpan.FromHours(24));
        using var later = await AuthedClient.ForAsync(sam, Ct);
        var nextDay = await GetAsync<GetMyAttendance.Response>(later, MyAttendance);

        Assert.Equal(TodayState.CheckedIn, sameDay.Today.State);
        Assert.Equal(
            (Tuesday, TodayState.NotCheckedIn),
            (nextDay.Today.WorkDate, nextDay.Today.State)
        );
        var monday = Assert.Single(nextDay.Days, d => d.Date == Monday);
        Assert.Equal(
            (AttendanceStatus.Incomplete, false),
            (monday.Status, monday.IsCurrentWorkDate)
        );
        Assert.Equal(1, nextDay.Summary.Incomplete);
    }

    private static async Task<ApiFactory> StartAsync(DateTimeOffset now)
    {
        var api = new ApiFactory(await TestDatabase.SharedAsync(), new FakeTimeProvider(now));
        _ = api.Server;
        return api;
    }
}

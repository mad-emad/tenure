using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>
/// Attendance's part of the demo story (09-demo.md §5.3, §5.5, SEED-20 to SEED-25), on a roster
/// from the People demo seed. The demo is provisioned on Wednesday 2027-03-10 at 13:00
/// in New York, a working day, so today's check-ins are seeded up to that time.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class AttendanceDemoSeedTests : IAsyncLifetime
{
    private static readonly DateTimeOffset P = new(2027, 3, 10, 18, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly T = new(2027, 3, 10);

    private ApiFactory _api = null!;
    private AsyncServiceScope _scope;
    private IDisposable _entered = null!;
    private AppDbContext _db = null!;
    private Guid _hrAdmin;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = new ApiFactory(await TestDatabase.SharedAsync(), new FakeTimeProvider(P));
        _scope = _api.Services.CreateAsyncScope();
        var created = await _scope
            .ServiceProvider.GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                OrganizationProfile.Demo,
                new NewOrganization
                {
                    Name = "Northstar Labs",
                    TimeZone = TestOrganization.TimeZone,
                    Currency = "USD",
                    DemoEndsAt = P.AddHours(4),
                },
                Ct
            );
        _hrAdmin = created.AdminEmployeeId;
        _entered = _scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(created.OrganizationId);
        _db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
    }

    public async ValueTask DisposeAsync()
    {
        _entered.Dispose();
        await _scope.DisposeAsync();
        await _api.DisposeAsync();
    }

    [Fact]
    [Trait("Req", "SEED-07")]
    public async Task There_are_the_two_shifts_and_every_person_works_one_from_their_joining_date()
    {
        var shifts = await _db.Set<Shift>().OrderBy(s => s.Name).ToListAsync(Ct);
        var assignments = await _db.Set<ShiftAssignment>().ToListAsync(Ct);
        var people = await _db.Set<Employee>().ToDictionaryAsync(e => e.Id, Ct);

        Assert.Equal(["Day shift", "Late shift"], shifts.Select(s => s.Name).ToList());
        Assert.Equal(
            (new TimeOnly(12, 0), 15),
            (shifts[1].StartTime, shifts[1].ShortfallAllowanceMinutes)
        );
        Assert.Equal(people.Count, assignments.Count);
        Assert.All(assignments, a => Assert.Equal(people[a.EmployeeId].JoiningDate, a.StartsOn));
        var late = assignments
            .Where(a => a.ShiftId == shifts[1].Id)
            .Select(a => people[a.EmployeeId].EmployeeNumber)
            .Order(StringComparer.Ordinal);
        Assert.Equal(
            ["NSL-1050", "NSL-1051", "NSL-1052", "NSL-1053", "NSL-1054", "NSL-1055", "NSL-1056"],
            late.ToList()
        );
    }

    [Fact]
    [Trait("Req", "SEED-20")]
    public async Task The_holiday_sets_hold_the_ten_weekday_dates_and_founders_day_at_one_and_a_half()
    {
        var sets = await _db.Set<HolidaySet>().OrderBy(s => s.Name).ToListAsync(Ct);
        var holidays = await _db.Set<Holiday>().ToListAsync(Ct);

        Assert.Equal(
            [("Northstar holidays", 1m), ("Support desk holidays", 1.5m)],
            sets.Select(s => (s.Name, s.PayMultiplier)).ToList()
        );
        Assert.Equal(10, holidays.Count(h => h.HolidaySetId == sets[0].Id));
        Assert.Equal(
            "Founders' Day",
            Assert.Single(holidays, h => h.HolidaySetId == sets[1].Id).Name
        );
        Assert.All(holidays, h =>
            Assert.False(h.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        );
        var community = Assert.Single(holidays, h =>
            string.Equals(h.Name, "Community Day", StringComparison.Ordinal)
        );
        Assert.InRange(community.Date.DayNumber - T.DayNumber, 1, 7);
    }

    [Fact]
    [Trait("Req", "SEED-22")]
    public async Task The_exceptions_and_corrections_tell_their_story()
    {
        var calendar = new DemoCalendar(T);

        Assert.Equal(
            [PunchKind.CheckIn],
            (await PunchesAsync(15, calendar.Before(3))).Select(p => p.Kind)
        );
        Assert.Equal(
            [PunchKind.CheckIn],
            (await PunchesAsync(22, calendar.Before(1))).Select(p => p.Kind)
        );
        Assert.Empty(await PunchesAsync(47, calendar.Before(9)));
        // The last working week has absences for the sign-in activity chart (DASH-16).
        foreach (var (number, back) in new[] { (34, 1), (37, 2), (42, 2), (38, 3), (35, 4) })
        {
            Assert.Empty(await PunchesAsync(number, calendar.Before(back)));
        }
        Assert.Equal(2, (await PunchesAsync(15, calendar.Before(4))).Count);
        var chloe = await PunchesAsync(53, calendar.Before(8));
        Assert.All(chloe, p => Assert.Equal(PunchSource.Correction, p.Source));
        Assert.Equal(
            OrgClock.ToInstant(calendar.Before(8), new TimeOnly(20, 10), Zone),
            chloe[1].OccurredAt
        );

        var corrections = await _db.Set<AttendanceCorrection>()
            .OrderBy(c => c.Date)
            .ToListAsync(Ct);
        Assert.Equal(
            [
                AttendanceCorrectionStatus.Rejected,
                AttendanceCorrectionStatus.Approved,
                AttendanceCorrectionStatus.Approved,
                AttendanceCorrectionStatus.Waiting,
                AttendanceCorrectionStatus.Waiting,
            ],
            corrections.Select(c => c.Status).ToList()
        );
        Assert.All(corrections.Where(c => c.Status != AttendanceCorrectionStatus.Waiting), c =>
            Assert.True(c.DecidedAt < P)
        );
    }

    [Fact]
    [Trait("Req", "SEED-06")]
    public async Task Each_correction_is_asked_for_after_its_day_and_before_its_decision()
    {
        var corrections = await _db.Set<AttendanceCorrection>().ToListAsync(Ct);

        Assert.NotEmpty(corrections);
        Assert.All(corrections, c =>
        {
            Assert.True(c.CreatedAt < P);
            Assert.True(c.CreatedAt > OrgClock.ToInstant(c.Date, new TimeOnly(23, 59), Zone));
            Assert.True(c.DecidedAt is null || c.CreatedAt <= c.DecidedAt);
        });
    }

    [Fact]
    [Trait("Req", "SEED-23")]
    public async Task Today_has_the_check_ins_whose_time_has_come_and_none_for_the_demo_people()
    {
        var today = await _db.Set<AttendanceDay>()
            .Where(d => d.Date == T)
            .Select(d => d.EmployeeId)
            .ToListAsync(Ct);
        var punches = await _db.Set<AttendancePunch>().ToListAsync(Ct);
        var ended = await _db.Set<Employee>().SingleAsync(e => e.EmployeeNumber == "NSL-1052", Ct);
        var lastDay = await _db.Set<AttendanceDay>()
            .Where(d => d.EmployeeId == ended.Id)
            .MaxAsync(d => d.Date, Ct);

        var onFullDayLeave = await (
            from day in _db.Set<LeaveRequestDay>()
            join req in _db.Set<LeaveRequest>() on day.LeaveRequestId equals req.Id
            where day.Date == T && day.IsActive && req.Status == LeaveRequestStatus.Approved
            group day by day.EmployeeId into g
            where g.Count() == 2
            select g.Key
        ).ToListAsync(Ct);

        // 54 Active today (09-demo.md §5.1), minus the 3 demo people and full-day leave (SEED-23).
        Assert.Equal(51 - onFullDayLeave.Count, today.Count);
        Assert.DoesNotContain(_hrAdmin, today);
        Assert.All(onFullDayLeave, id => Assert.DoesNotContain(id, today));
        Assert.All(punches, p => Assert.True(p.OccurredAt <= P, $"{p.OccurredAt} is after P"));
        Assert.True(lastDay <= ended.EndDate);
        Assert.False(await _db.Set<AttendanceDay>().AnyAsync(d => d.Date > T, Ct));
    }

    private static TimeZoneInfo Zone =>
        TimeZoneInfo.FindSystemTimeZoneById(TestOrganization.TimeZone);

    private Task<List<AttendancePunch>> PunchesAsync(int number, DateOnly date) =>
        (
            from p in _db.Set<AttendancePunch>()
            join d in _db.Set<AttendanceDay>() on p.AttendanceDayId equals d.Id
            join e in _db.Set<Employee>() on d.EmployeeId equals e.Id
            where e.EmployeeNumber == $"NSL-{1000 + number}" && d.Date == date
            orderby p.OccurredAt
            select p
        ).ToListAsync(Ct);
}

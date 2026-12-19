using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>
/// Test data for attendance, written through the application's context. Dates are before the
/// shared clock's today (Wednesday 2027-03-10, 05:00 in New York), so no test moves the clock.
/// </summary>
public static class AttendanceBuilders
{
    /// <summary>A Monday well before the shared clock's today.</summary>
    public static readonly DateOnly Joined = new(2027, 1, 4);

    /// <summary>Monday and Tuesday of the shared clock's week: past working days.</summary>
    public static readonly DateOnly Monday = new(2027, 3, 8);

    public static readonly DateOnly Tuesday = new(2027, 3, 9);

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(
        TestOrganization.TimeZone
    );

    public static DateTimeOffset At(DateOnly date, string time) =>
        OrgClock.ToInstant(
            date,
            TimeOnly.Parse(time, System.Globalization.CultureInfo.InvariantCulture),
            Zone
        );

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode status)
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == status, $"{(int)response.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, Json)!;
    }

    public static async Task<T> GetAsync<T>(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        return await ReadAsync<T>(response, HttpStatusCode.OK);
    }

    public static Task<HttpResponseMessage> PostAsync(HttpClient client, string url, object body) =>
        client.PostAsJsonAsync(url, body, Json, TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> PutAsync(HttpClient client, string url, object body) =>
        client.PutAsJsonAsync(url, body, Json, TestContext.Current.CancellationToken);

    /// <summary>The "Standard" shift every organization gets on creation.</summary>
    public static Task<Guid> StandardShiftIdAsync(this TestOrganization organization) =>
        organization.ReadAsync(db =>
            db.Set<Shift>()
                .Where(s => s.Name == "Standard")
                .Select(s => s.Id)
                .SingleAsync(TestContext.Current.CancellationToken)
        );

    /// <summary>A person who joined on <see cref="Joined"/> and works the given shift since.</summary>
    public static async Task<TestPerson> AddStaffAsync(
        this TestOrganization organization,
        CancellationToken ct,
        string name = "Sam Staff",
        TestPerson? manager = null,
        bool admin = false,
        Guid? shiftId = null
    )
    {
        var person = await organization.AddPersonAsync(
            ct,
            name,
            manager,
            admin,
            joiningDate: Joined
        );
        await organization.AssignShiftAsync(
            person,
            shiftId ?? await organization.StandardShiftIdAsync(),
            Joined,
            ct
        );
        return person;
    }

    public static Task AssignShiftAsync(
        this TestOrganization organization,
        TestPerson person,
        Guid shiftId,
        DateOnly startsOn,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            (_, db) =>
            {
                db.Add(new ShiftAssignment(person.Id, shiftId, startsOn, ""));
                return Task.CompletedTask;
            },
            ct
        );

    public static async Task<Guid> AddShiftAsync(
        this TestOrganization organization,
        string name,
        string start,
        string end,
        CancellationToken ct,
        int[]? workingDays = null,
        int fullDayMinutes = 480
    )
    {
        var days = workingDays ?? [1, 2, 3, 4, 5];
        var shift = new Shift(
            name,
            TimeOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            TimeOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture),
            fullDayMinutes,
            fullDayMinutes / 2,
            days
        );
        await organization.WriteAsync(
            (_, db) =>
            {
                db.Add(shift);
                return Task.CompletedTask;
            },
            ct
        );
        return shift.Id;
    }

    /// <summary>A holiday set with one holiday, linked to the shift.</summary>
    public static async Task<Guid> AddHolidayAsync(
        this TestOrganization organization,
        Guid shiftId,
        DateOnly date,
        string name,
        CancellationToken ct,
        decimal multiplier = 2m
    )
    {
        var set = new HolidaySet($"{name} set", "", multiplier);
        var holiday = new Holiday(set.Id, date, name);
        await organization.WriteAsync(
            (_, db) =>
            {
                db.AddRange(
                    set,
                    holiday,
                    new ShiftHolidaySet(shiftId, set.Id, organization.Api.Clock.GetUtcNow())
                );
                return Task.CompletedTask;
            },
            ct
        );
        return holiday.Id;
    }

    /// <summary>"09:00-12:00,13:00-" in the organization's zone; an empty end leaves it open.</summary>
    public static Task AddPunchesAsync(
        this TestOrganization organization,
        TestPerson person,
        DateOnly date,
        string pairs,
        CancellationToken ct,
        PunchSource source = PunchSource.Self
    ) =>
        organization.WriteAsync(
            (_, db) =>
            {
                var day = new AttendanceDay(person.Id, date);
                db.Add(day);
                foreach (var pair in pairs.Split(','))
                {
                    var times = pair.Split('-');
                    db.Add(
                        new AttendancePunch(day.Id, PunchKind.CheckIn, At(date, times[0]), source)
                    );
                    if (times[1].Length > 0)
                    {
                        db.Add(
                            new AttendancePunch(
                                day.Id,
                                PunchKind.CheckOut,
                                At(date, times[1]),
                                source
                            )
                        );
                    }
                }

                return Task.CompletedTask;
            },
            ct
        );

    /// <summary>Approved leave on one date: both halves, or the one given.</summary>
    public static Task AddApprovedLeaveAsync(
        this TestOrganization organization,
        TestPerson person,
        DateOnly date,
        CancellationToken ct,
        DayHalf? half = null
    ) =>
        organization.WriteAsync(
            (_, db) =>
            {
                // Attendance tests need only the approved state, so it is set directly here
                // instead of going through Leave's approval.
                var policy = LeavePolicy.Unpaid($"Unpaid {Guid.NewGuid():N}", Joined);
                var request = new LeaveRequest(
                    person.Id,
                    policy.Id,
                    date,
                    date,
                    "Away for the day"
                );
                db.AddRange(policy, request);
                var entry = db.Entry(request);
                entry.Property(r => r.Status).CurrentValue = LeaveRequestStatus.Approved;
                entry.Property(r => r.DecidedAt).CurrentValue = organization.Api.Clock.GetUtcNow();
                foreach (
                    var h in half is { } one ? [one] : new[] { DayHalf.Morning, DayHalf.Afternoon }
                )
                {
                    db.Add(new LeaveRequestDay(request, date, h));
                }

                return Task.CompletedTask;
            },
            ct
        );

    public static Task<
        IReadOnlyList<(PunchKind Kind, DateTimeOffset At, PunchSource Source)>
    > PunchesAsync(this TestOrganization organization, TestPerson person, DateOnly date) =>
        organization.ReadAsync(async db =>
            (
                await (
                    from p in db.Set<AttendancePunch>()
                    join d in db.Set<AttendanceDay>() on p.AttendanceDayId equals d.Id
                    where d.EmployeeId == person.Id && d.Date == date
                    orderby p.OccurredAt
                    select new
                    {
                        p.Kind,
                        p.OccurredAt,
                        p.Source,
                    }
                ).ToListAsync(TestContext.Current.CancellationToken)
            )
                .Select(p => (p.Kind, p.OccurredAt, p.Source))
                .ToList() as IReadOnlyList<(PunchKind Kind, DateTimeOffset At, PunchSource Source)>
        );

    public static async Task<IReadOnlyList<string>> ActionsAsync(
        this TestOrganization organization,
        Guid entityId
    ) =>
        await organization.ReadAsync(db =>
            db.Set<Tenure.Api.Common.Activity.AuditEvent>()
                .Where(e => e.EntityId == entityId)
                .OrderBy(e => e.OccurredAt)
                .ThenBy(e => e.Id)
                .Select(e => e.Action)
                .ToListAsync(TestContext.Current.CancellationToken)
        );
}

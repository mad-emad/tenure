using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// The structure part of Attendance's demo story (09-demo.md §5.2, §5.3): the Day and Late
/// shifts, the two holiday sets with their ten dates, and every roster person's assignment from
/// their joining date (SEED-06: every Active person has exactly one current shift). The days,
/// exceptions and corrections are <see cref="AttendanceRecordsDemoSeed"/>.
/// </summary>
public sealed class AttendanceDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>
    /// After the people (the roster), before their records (API-41). The Demo module records this
    /// value in <c>DemoSeedOrder.cs</c>.
    /// </summary>
    public int Order => Demo.DemoSeedOrder.Attendance;

    /// <summary>Roster numbers on the Late shift: Customer Support below its head.</summary>
    private const int FirstLateShift = 50;

    private const int LastLateShift = 56;

    // 09-demo.md gives the start, end and allowance; the full-day and half-day hours are those of
    // the default shift (an 8 h day and half of it).
    private const int FullDayMinutes = 480;
    private const int HalfDayMinutes = 240;
    private const int AllowanceMinutes = 15;

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var day = AddShift("Day shift", new TimeOnly(9, 0), new TimeOnly(17, 0), TagColor.Blue);
        var late = AddShift(
            "Late shift",
            new TimeOnly(12, 0),
            new TimeOnly(20, 0),
            TagColor.Violet
        );
        context.Register("shift:day-shift", day.Id);
        context.Register("shift:late-shift", late.Id);
        AddHolidaySets(context, day, late);

        foreach (var person in (await AttendanceDemoStory.RosterAsync(db, ct)).Values)
        {
            var shift = person.Number is >= FirstLateShift and <= LastLateShift ? late : day;
            db.Add(new ShiftAssignment(person.Id, shift.Id, person.JoiningDate, ""));
        }
    }

    private Shift AddShift(string name, TimeOnly start, TimeOnly end, TagColor color)
    {
        int[] mondayToFriday = [1, 2, 3, 4, 5];
        var shift = new Shift(name, start, end, FullDayMinutes, HalfDayMinutes, mondayToFriday);
        shift.Change(
            name,
            "",
            color,
            start,
            end,
            FullDayMinutes,
            HalfDayMinutes,
            AllowanceMinutes,
            mondayToFriday
        );
        db.Add(shift);
        return shift;
    }

    // "Northstar holidays" (1.00, ten dates, both shifts) and "Support desk holidays" (1.50,
    // Founders' Day only, the Late shift), each date adjusted to a weekday.
    private void AddHolidaySets(DemoSeedContext context, Shift day, Shift late)
    {
        var now = clock.Now;
        var northstar = new HolidaySet("Northstar holidays", "The company's public holidays.", 1m);
        var support = new HolidaySet(
            "Support desk holidays",
            "Holiday work on the support desk is paid at one and a half times.",
            1.5m
        );
        db.AddRange(northstar, support);
        db.AddRange(
            new ShiftHolidaySet(day.Id, northstar.Id, now),
            new ShiftHolidaySet(late.Id, northstar.Id, now),
            new ShiftHolidaySet(late.Id, support.Id, now)
        );
        context.Register("holiday-set:northstar-holidays", northstar.Id);
        context.Register("holiday-set:support-desk-holidays", support.Id);

        foreach (var (key, name, offset) in DemoCalendar.Holidays)
        {
            var date = DemoCalendar.HolidayDate(context.Today, offset);
            var holiday = new Holiday(northstar.Id, date, name);
            db.Add(holiday);
            context.Register($"holiday:{key}", holiday.Id);
            if (string.Equals(key, "founders-day", StringComparison.Ordinal))
            {
                db.Add(new Holiday(support.Id, date, name));
            }
        }
    }
}

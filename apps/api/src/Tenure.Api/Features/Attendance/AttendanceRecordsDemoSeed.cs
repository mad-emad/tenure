using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// The records part of Attendance's demo story (09-demo.md SEED-20 to SEED-25, §5.5): sixty days
/// of check-ins by rule, the exceptions table, today's check-ins up to now, and corrections C1 to
/// C5. It runs after the Leave seed, because approved leave decides which days have no record.
/// </summary>
public sealed class AttendanceRecordsDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>
    /// After every person and their leave (API-41). The Demo module records this value in
    /// <c>DemoSeedOrder.cs</c>.
    /// </summary>
    public int Order => Demo.DemoSeedOrder.AttendanceRecords;

    private const int HistoryDays = 60;

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var story = new Story(
            context,
            clock.Zone,
            clock.Now,
            new DemoCalendar(context.Today),
            await AttendanceDemoStory.RosterAsync(db, ct),
            await AttendanceDemoStory.ApprovedLeaveAsync(db, ct)
        );
        var exceptions = Exceptions(story);
        foreach (var person in story.Roster.Values.Where(p => p.MayHaveAttendance))
        {
            AddHistory(story, person, exceptions);
        }

        foreach (var ((number, date), punches) in exceptions)
        {
            if (
                punches.Count > 0
                && story.Roster.TryGetValue(number, out var person)
                && Story.Employed(person, date)
            )
            {
                AddDay(person.Id, date, punches);
            }
        }

        AddToday(story);
        var submissions = AddCorrections(story);
        await db.SaveChangesAsync(ct);

        // The insert stamps CreatedAt with now. A correction is asked for at 09:00 on the working
        // day after the day it corrects, and never after its decision (SEED-06).
        foreach (var (correction, submitted) in submissions)
        {
            db.Entry(correction).Property(row => row.CreatedAt).CurrentValue = new[]
            {
                submitted,
                story.Now,
                correction.DecidedAt ?? story.Now,
            }.Min();
        }

        await db.SaveChangesAsync(ct);
    }

    // SEED-20: every working day from max(T−60, joining) to min(WD−1, last day), except the
    // exceptions and approved full-day leave.
    private void AddHistory(
        Story story,
        RosterPerson person,
        Dictionary<(int, DateOnly), List<SeedPunch>> exceptions
    )
    {
        var today = story.Context.Today;
        var first = Later(today.AddDays(-HistoryDays), person.JoiningDate);
        var last = story.Calendar.Before(1);
        if (person.EndDate is { } end && end < last)
        {
            last = end;
        }

        for (var date = first; date <= last; date = date.AddDays(1))
        {
            var leave = story.Leave(person.Id, date);
            if (
                story.Calendar.IsWorkingDay(date)
                && !exceptions.ContainsKey((person.Number, date))
                && leave != LeavePortion.Full
            )
            {
                AddDay(person.Id, date, Regular(story, person.Number, date, leave));
            }
        }
    }

    // SEED-23: on a working day, everyone but the demo people and anyone on full-day leave has
    // the check-in and check-out whose computed time has come; nothing on a day off.
    private void AddToday(Story story)
    {
        var today = story.Context.Today;
        if (!story.Calendar.IsWorkingDay(today))
        {
            return;
        }

        Guid[] demoPeople =
        [
            story.Context.HrAdminId,
            story.Context.TeamLeadId,
            story.Context.ContributorId,
        ];
        foreach (
            var person in story.Roster.Values.Where(p =>
                p.MayHaveAttendance && Story.Employed(p, today)
            )
        )
        {
            var leave = story.Leave(person.Id, today);
            if (demoPeople.Contains(person.Id) || leave == LeavePortion.Full)
            {
                continue;
            }

            var punches = Regular(story, person.Number, today, leave)
                .Where(p => OrgClock.ToInstant(today, p.Time, story.Zone) <= story.Now)
                .ToList();
            if (punches.Count > 0)
            {
                AddDay(person.Id, today, punches);
            }
        }
    }

    // SEED-21: s − 20 min + ((7r + 13i) mod 41) min, then 8 h + ((11r + 5i) mod 31) min later;
    // on a half-day leave the other half is worked for 4 h 5 min.
    private static List<SeedPunch> Regular(
        Story story,
        int number,
        DateOnly date,
        LeavePortion leave
    )
    {
        var start = Story.ShiftStart(number);
        var i = story.Context.Today.DayNumber - date.DayNumber;
        var checkIn =
            leave == LeavePortion.Morning
                ? start.AddHours(4).AddMinutes(((7 * number) + (13 * i)) % 11)
                : start.AddMinutes(-20 + (((7 * number) + (13 * i)) % 41));
        var length = leave == LeavePortion.None ? 480 + (((11 * number) + (5 * i)) % 31) : 245;
        return [In(checkIn), Out(checkIn.AddMinutes(length))];
    }

    // SEED-22: each entry replaces the rule for that person and day; an empty list is an absence.
    private static Dictionary<(int, DateOnly), List<SeedPunch>> Exceptions(Story story)
    {
        DateOnly Wd(int n) => story.Calendar.Before(n);
        var founders = DemoCalendar.HolidayDate(story.Context.Today, -24);
        List<SeedPunch> Pair(int h1, int m1, int h2, int m2) => [In(new(h1, m1)), Out(new(h2, m2))];
        var chloe = Regular(story, 53, Wd(8), LeavePortion.None);
        var kofi = Regular(story, 10, Wd(13), LeavePortion.None);
        return new()
        {
            [(15, Wd(3))] = [In(new(9, 2))],
            [(22, Wd(1))] = [In(new(8, 51))],
            [(47, Wd(9))] = [],
            [(43, Wd(14))] = [],
            [(54, Wd(20))] = [],
            [(48, Wd(5))] = [],
            // The last week has absences too, so the sign-in activity chart has them (DASH-16).
            [(34, Wd(1))] = [],
            [(37, Wd(2))] = [],
            [(42, Wd(2))] = [],
            [(38, Wd(3))] = [],
            [(35, Wd(4))] = [],
            [(22, Wd(11))] = Pair(9, 5, 13, 25),
            [(29, Wd(6))] = Pair(8, 58, 13, 28),
            [(46, Wd(17))] = Pair(9, 10, 13, 25),
            [(51, founders)] = Pair(12, 0, 18, 0),
            [(53, founders)] = Pair(12, 0, 18, 0),
            [(54, founders)] = Pair(12, 0, 18, 0),
            // C4 and C5 were approved: the day holds the corrected times with source Correction.
            [(53, Wd(8))] =
            [
                chloe[0] with
                {
                    Source = PunchSource.Correction,
                },
                Out(new(20, 10), PunchSource.Correction),
            ],
            [(10, Wd(13))] =
            [
                In(new(8, 45), PunchSource.Correction),
                kofi[1] with
                {
                    Source = PunchSource.Correction,
                },
            ],
        };
    }

    // 09-demo.md §5.5: who asks, for which working day before T, the times asked, the reason,
    // the approver, and the decision with its working day (none for a Waiting one).
    private static readonly CorrectionSeed[] Corrections =
    [
        new("c1", 15, 3, new(9, 2), new(17, 35), "Forgot to check out after the release call.", 14),
        new("c2", 15, 15, new(9, 0), null, "I was in at nine for the stand-up.", 14)
        {
            DecidedOn = 14,
            Rejection = "The recorded time matches the stand-up attendance, so it stays.",
        },
        new("c3", 43, 4, new(8, 30), null, "Client call from home before coming in.", 40),
        new("c4", 53, 8, null, new(20, 10), "Stayed to clear the evening support queue.", 50)
        {
            DecidedOn = 7,
        },
        new("c5", 10, 13, new(8, 45), null, "The badge reader missed my check-in at 08:45.", 8)
        {
            DecidedOn = 12,
        },
    ];

    /// <summary>A decision is seeded at 10:00 local on its day.</summary>
    private static readonly TimeOnly DecisionTime = new(10, 0);

    /// <summary>A correction is asked for at 09:00 local.</summary>
    private static readonly TimeOnly SubmissionTime = new(9, 0);

    private List<(AttendanceCorrection Correction, DateTimeOffset Submitted)> AddCorrections(
        Story story
    )
    {
        var added = new List<(AttendanceCorrection, DateTimeOffset)>();
        foreach (var seed in Corrections)
        {
            if (AddCorrection(story, seed) is { } correction)
            {
                var asked = story.Calendar.OnOrAfter(correction.Date.AddDays(1));
                added.Add((correction, story.At(asked, SubmissionTime)));
            }
        }

        return added;
    }

    // A time the correction does not change is the rule's time for that day. Without its
    // requester or approver in the roster, a correction is left out.
    private AttendanceCorrection? AddCorrection(Story story, CorrectionSeed seed)
    {
        var date = story.Calendar.Before(seed.WorkingDaysBack);
        if (
            !story.Roster.TryGetValue(seed.Number, out var person)
            || !story.Roster.TryGetValue(seed.Approver, out var decider)
            || !Story.Employed(person, date)
        )
        {
            return null;
        }

        var rule = Regular(story, seed.Number, date, LeavePortion.None);
        var correction = new AttendanceCorrection(
            person.Id,
            date,
            seed.Reason,
            story.At(date, seed.CheckIn ?? rule[0].Time),
            story.At(date, seed.CheckOut ?? rule[1].Time)
        );
        if (seed.DecidedOn is { } decided)
        {
            var at = story.At(story.Calendar.Before(decided), DecisionTime);
            if (seed.Rejection is { } note)
            {
                correction.Reject(decider.Id, at, note);
            }
            else
            {
                correction.Approve(decider.Id, at, null);
            }
        }

        db.Add(correction);
        story.Context.Register($"attendance-correction:{seed.Key}", correction.Id);
        return correction;
    }

    private void AddDay(Guid employeeId, DateOnly date, List<SeedPunch> punches)
    {
        var day = new AttendanceDay(employeeId, date);
        db.Add(day);
        foreach (var punch in punches)
        {
            db.Add(
                new AttendancePunch(
                    day.Id,
                    punch.Kind,
                    OrgClock.ToInstant(date, punch.Time, clock.Zone),
                    punch.Source
                )
            );
        }
    }

    private static DateOnly Later(DateOnly a, DateOnly b) => a > b ? a : b;

    private static SeedPunch In(TimeOnly time, PunchSource source = PunchSource.Self) =>
        new(PunchKind.CheckIn, time, source);

    private static SeedPunch Out(TimeOnly time, PunchSource source = PunchSource.Self) =>
        new(PunchKind.CheckOut, time, source);

    private sealed record SeedPunch(PunchKind Kind, TimeOnly Time, PunchSource Source);

    private sealed record CorrectionSeed(
        string Key,
        int Number,
        int WorkingDaysBack,
        TimeOnly? CheckIn,
        TimeOnly? CheckOut,
        string Reason,
        int Approver
    )
    {
        public int? DecidedOn { get; init; }

        public string? Rejection { get; init; }
    }

    private sealed record Story(
        DemoSeedContext Context,
        TimeZoneInfo Zone,
        DateTimeOffset Now,
        DemoCalendar Calendar,
        Dictionary<int, RosterPerson> Roster,
        Dictionary<(Guid, DateOnly), LeavePortion> ApprovedLeave
    )
    {
        private const int FirstLateShift = 50;
        private const int LastLateShift = 56;

        public static TimeOnly ShiftStart(int number) =>
            number is >= FirstLateShift and <= LastLateShift ? new(12, 0) : new(9, 0);

        public LeavePortion Leave(Guid id, DateOnly date) =>
            ApprovedLeave.TryGetValue((id, date), out var portion) ? portion : LeavePortion.None;

        public static bool Employed(RosterPerson person, DateOnly date) =>
            date >= person.JoiningDate && (person.EndDate is not { } end || date <= end);

        public DateTimeOffset At(DateOnly date, TimeOnly time) =>
            OrgClock.ToInstant(date, time, Zone);
    }
}

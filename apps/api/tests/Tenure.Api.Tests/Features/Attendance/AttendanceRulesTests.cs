using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Attendance;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>
/// The pure calculations of attendance and shifts, with the worked examples of
/// 02-rules/attendance.md and 02-rules/shifts-and-holidays.md as test vectors (TEST-31, TEST-32).
/// </summary>
[Trait("Kind", "Unit")]
public sealed class AttendanceRulesTests
{
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById(
        "America/New_York"
    );
    private static readonly TimeZoneInfo Lisbon = TimeZoneInfo.FindSystemTimeZoneById(
        "Europe/Lisbon"
    );

    // Monday 2026-12-07.
    private static readonly DateOnly Monday = new(2026, 12, 7);

    [Fact]
    [Trait("Req", "ATT-12")]
    public void Worked_time_is_real_elapsed_seconds_kept_in_whole_minutes_and_the_late_check_out_stays_on_monday()
    {
        var shift = Shifts.Day();
        var schedule = Schedule(shift);
        PunchFact[] punches =
        [
            In("2026-12-07T13:58:21Z"),
            Out("2026-12-07T17:31:05Z"),
            In("2026-12-07T18:15:40Z"),
            Out("2026-12-08T01:20:02Z"),
        ];

        Assert.Equal(637, AttendanceRules.WorkedMinutes(punches));
        Assert.All(punches, p => Assert.Equal(Monday, schedule.WorkDate(p.OccurredAt, NewYork)));
    }

    [Theory]
    [Trait("Req", "ATT-21")]
    [InlineData("09:02-17:00", 478, AttendanceStatus.Present)]
    [InlineData("08:58-12:31,13:15-17:20", 458, AttendanceStatus.HalfDay)]
    [InlineData("09:00-12:50", 230, AttendanceStatus.HalfDay)]
    [InlineData("09:00-12:40", 220, AttendanceStatus.Absent)]
    [InlineData("09:00-12:00,13:00-", 180, AttendanceStatus.Incomplete)]
    public void The_day_status_uses_the_shortfall_allowance(
        string pairs,
        int worked,
        AttendanceStatus status
    )
    {
        var shift = Shifts.Day(allowance: 15);

        var day = Calculate(Monday, Punches(Monday, pairs), shift, current: Monday.AddDays(2));

        Assert.Equal(status, day.Status);
        Assert.Equal(worked, day.WorkedMinutes);
    }

    [Fact]
    [Trait("Req", "ATT-55")]
    public void An_approved_correction_of_09_04_to_17_10_gives_8_h_06_min_and_present()
    {
        var day = Calculate(
            Monday,
            Punches(Monday, "09:04-17:10"),
            Shifts.Day(),
            Monday.AddDays(2)
        );

        Assert.Equal(486, day.WorkedMinutes);
        Assert.Equal(AttendanceStatus.Present, day.Status);
    }

    [Theory]
    [Trait("Req", "ATT-22")]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void An_open_check_in_is_incomplete_on_the_current_work_date_and_after_it(
        int daysLater,
        bool past
    )
    {
        var day = Calculate(
            Monday,
            Punches(Monday, "09:00-"),
            Shifts.Day(),
            Monday.AddDays(daysLater)
        );

        Assert.Equal(AttendanceStatus.Incomplete, day.Status);
        Assert.Equal(!past, day.IsCurrentWorkDate);
        Assert.Equal((0m, 0m), (day.Expected, day.Attended));
    }

    [Theory]
    [Trait("Req", "ATT-23")]
    [InlineData(1, AttendanceStatus.Absent, 1)]
    [InlineData(0, AttendanceStatus.NotCheckedIn, 0)]
    [InlineData(-1, AttendanceStatus.NotCheckedIn, 0)]
    public void A_working_day_without_punches_is_absent_once_past(
        int daysLater,
        AttendanceStatus status,
        int expected
    )
    {
        var day = Calculate(Monday, [], Shifts.Day(), Monday.AddDays(daysLater));

        Assert.Equal(status, day.Status);
        Assert.Equal(expected, day.Expected);
    }

    [Fact]
    [Trait("Req", "ATT-24")]
    public void The_label_order_is_holiday_then_leave_then_weekend_then_worked()
    {
        var shift = Shifts.Day();
        var holiday = new HolidayFact(Guid.NewGuid(), "Founders' Day", 2m);
        var saturday = new DateOnly(2026, 12, 12);
        var later = Monday.AddDays(10);

        Assert.Equal(
            AttendanceStatus.Holiday,
            Calculate(Monday, [], shift, later, holiday, LeavePortion.Full).Status
        );
        Assert.Equal(
            AttendanceStatus.Leave,
            Calculate(Monday, [], shift, later, null, LeavePortion.Full).Status
        );
        Assert.Equal(
            AttendanceStatus.Holiday,
            Calculate(saturday, [], shift, later, holiday).Status
        );
        Assert.Equal(AttendanceStatus.Weekend, Calculate(saturday, [], shift, later).Status);
        Assert.Null(
            AttendanceRules.Day(Monday, [], shift, null, LeavePortion.None, employed: false, later)
        );
        Assert.Null(
            AttendanceRules.Day(Monday, [], null, null, LeavePortion.None, employed: true, later)
        );
    }

    [Fact]
    [Trait("Req", "ATT-25")]
    public void Holiday_and_weekend_work_keep_their_label_and_show_the_hours()
    {
        var shift = Shifts.Day();
        var holiday = new HolidayFact(Guid.NewGuid(), "Founders' Day", 1.5m);
        var saturday = new DateOnly(2026, 12, 12);

        var onHoliday = Calculate(
            Monday,
            Punches(Monday, "12:00-18:00"),
            shift,
            Monday.AddDays(3),
            holiday
        );
        var onWeekend = Calculate(
            saturday,
            Punches(saturday, "09:00-14:00"),
            shift,
            saturday.AddDays(3)
        );

        Assert.Equal(
            (AttendanceStatus.Holiday, 360, 0m),
            (onHoliday.Status, onHoliday.WorkedMinutes, onHoliday.Expected)
        );
        Assert.Equal(1.5m, onHoliday.Holiday!.Multiplier);
        Assert.Equal(
            (AttendanceStatus.Weekend, 300, 0m),
            (onWeekend.Status, onWeekend.WorkedMinutes, onWeekend.Expected)
        );
    }

    [Theory]
    [Trait("Req", "ATT-27")]
    [InlineData("13:00-17:05", 3, OtherHalf.Worked, "0.5", "0.5")]
    [InlineData("13:00-15:00", 3, OtherHalf.Absent, "0.5", "0")]
    [InlineData("", 3, OtherHalf.Absent, "0.5", "0")]
    [InlineData("13:00-", 3, OtherHalf.Incomplete, "0", "0")]
    [InlineData("", 0, OtherHalf.Pending, "0", "0")]
    public void Half_day_leave_judges_the_other_half(
        string pairs,
        int daysLater,
        OtherHalf other,
        string expected,
        string attended
    )
    {
        var day = Calculate(
            Monday,
            Punches(Monday, pairs),
            Shifts.Day(),
            Monday.AddDays(daysLater),
            leave: LeavePortion.Morning
        );

        Assert.Equal(AttendanceStatus.HalfDayLeave, day.Status);
        Assert.Equal(DayHalf.Morning, day.LeaveHalf);
        Assert.Equal(
            (other, Number(expected), Number(attended)),
            (day.OtherHalf!.Value, day.Expected, day.Attended)
        );
    }

    [Fact]
    [Trait("Req", "ATT-31")]
    public void The_november_percentage_is_91_4_and_90_9_with_one_forgotten_check_out()
    {
        Assert.Equal(91.4m, NovemberSummary(forgotten: false).Percentage);
        Assert.Equal(17.5m, NovemberSummary(forgotten: false).Expected);
        Assert.Equal(16m, NovemberSummary(forgotten: false).Attended);
        Assert.Equal(90.9m, NovemberSummary(forgotten: true).Percentage);
    }

    [Fact]
    [Trait("Req", "ATT-32")]
    public void The_summary_counts_statuses_and_averages_the_days_with_hours()
    {
        var summary = NovemberSummary(forgotten: false);

        Assert.Equal(
            (15, 1, 1, 2, 1, 1),
            (
                summary.Present,
                summary.HalfDay,
                summary.Absent,
                summary.Leave,
                summary.HalfDayLeave,
                summary.Holiday
            )
        );
        // November 2026 starts on a Sunday: nine Saturdays and Sundays.
        Assert.Equal(9, summary.Weekend);
        // 15 x 8 h, 5 h on the half day, 4 h 20 on the afternoon of 18 November, over 17 dates.
        Assert.Equal(7760, summary.TotalWorkedMinutes);
        Assert.Equal(456, summary.AverageWorkedMinutes);
        Assert.Equal(0, summary.HolidaysWorked);
    }

    [Theory]
    [Trait("Req", "ATT-31")]
    [InlineData("0", "0", null)]
    [InlineData("1", "2", "50.0")]
    [InlineData("2", "3", "66.7")]
    [InlineData("1", "8", "12.5")]
    [InlineData("1", "16", "6.3")]
    public void The_percentage_rounds_half_away_from_zero_and_is_absent_with_nothing_expected(
        string attended,
        string expected,
        string? percentage
    ) =>
        Assert.Equal(
            percentage is null ? null : Number(percentage),
            AttendanceRules.Percentage(Number(attended), Number(expected))
        );

    [Fact]
    [Trait("Req", "ATT-30")]
    public void The_current_work_date_is_not_in_the_summary()
    {
        var shift = Shifts.Day();
        var days = new[]
        {
            Calculate(Monday, Punches(Monday, "09:00-17:00"), shift, Monday.AddDays(1)),
            Calculate(
                Monday.AddDays(1),
                Punches(Monday.AddDays(1), "09:00-10:00"),
                shift,
                Monday.AddDays(1)
            ),
        };

        var summary = AttendanceRules.Summarize(days, Monday.AddDays(1));

        Assert.Equal((1, 0, 100m), (summary.Present, summary.Absent, summary.Percentage!.Value));
    }

    [Fact]
    [Trait("Req", "ATT-42")]
    public void Mark_full_day_writes_the_day_shift_and_the_overnight_shift_on_monday_and_skips_leave()
    {
        var now = Instant(new DateOnly(2026, 12, 8), new TimeOnly(18, 30), NewYork);
        var ana = Schedule(Shifts.Day());
        var ben = Schedule(Shifts.Overnight());

        var a = AttendanceRules.PlanFullDay(
            Monday,
            false,
            ana,
            LeavePortion.None,
            false,
            false,
            now,
            NewYork
        );
        var b = AttendanceRules.PlanFullDay(
            Monday,
            false,
            ben,
            LeavePortion.None,
            false,
            false,
            now,
            NewYork
        );
        var c = AttendanceRules.PlanFullDay(
            Monday,
            false,
            ana,
            LeavePortion.Full,
            false,
            false,
            now,
            NewYork
        );

        Assert.Equal(
            (null, Instant(Monday, new(9, 0), NewYork), Instant(Monday, new(17, 0), NewYork)),
            a
        );
        Assert.Equal(Instant(Monday, new(22, 0), NewYork), b.CheckIn);
        Assert.Equal(Instant(Monday.AddDays(1), new(6, 0), NewYork), b.CheckOut);
        Assert.Equal(Monday, ben.WorkDate(b.CheckOut, NewYork));
        Assert.Equal(FullDaySkipReason.Leave, c.Skip);
    }

    [Theory]
    [Trait("Req", "ATT-42")]
    [InlineData(true, false, false, false, "2026-12-08T23:00:00Z", FullDaySkipReason.Self)]
    [InlineData(false, true, false, false, "2026-12-08T23:00:00Z", FullDaySkipReason.Leave)]
    [InlineData(false, false, true, false, "2026-12-08T23:00:00Z", FullDaySkipReason.HasPunches)]
    [InlineData(false, false, true, true, "2026-12-08T23:00:00Z", null)]
    [InlineData(false, false, false, false, "2026-12-07T21:59:00Z", FullDaySkipReason.NotOver)]
    public void Mark_full_day_skips_with_the_reason(
        bool self,
        bool halfLeave,
        bool hasPunches,
        bool replace,
        string now,
        FullDaySkipReason? skip
    )
    {
        var plan = AttendanceRules.PlanFullDay(
            Monday,
            self,
            Schedule(Shifts.Day()),
            halfLeave ? LeavePortion.Afternoon : LeavePortion.None,
            hasPunches,
            replace,
            DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture),
            NewYork
        );

        Assert.Equal(skip, plan.Skip);
    }

    [Fact]
    [Trait("Req", "ATT-42")]
    public void Mark_full_day_skips_outside_employment_without_a_shift_on_a_holiday_and_on_a_weekend()
    {
        var now = DateTimeOffset.Parse(
            "2026-12-20T00:00:00Z",
            System.Globalization.CultureInfo.InvariantCulture
        );
        var shift = Shifts.Day();
        var joined = new PersonSchedule(
            Monday.AddDays(1),
            null,
            [new(Monday.AddDays(1), shift)],
            []
        );
        var noShift = new PersonSchedule(Monday, null, [], []);
        var holiday = Schedule(
            shift,
            [new LinkedHoliday(shift.Id, Guid.NewGuid(), Monday, "Founders' Day", 1m, "Set")]
        );

        FullDaySkipReason? Skip(PersonSchedule s, DateOnly d) =>
            AttendanceRules
                .PlanFullDay(d, false, s, LeavePortion.None, false, false, now, NewYork)
                .Skip;

        Assert.Equal(FullDaySkipReason.OutsideEmployment, Skip(joined, Monday));
        Assert.Equal(FullDaySkipReason.NoShift, Skip(noShift, Monday));
        Assert.Equal(FullDaySkipReason.Holiday, Skip(holiday, Monday));
        Assert.Equal(
            FullDaySkipReason.NotWorkingDay,
            Skip(Schedule(shift), new DateOnly(2026, 12, 12))
        );
    }

    [Theory]
    [Trait("Req", "SHF-10")]
    [InlineData("day", "2026-12-08 00:40", "2026-12-07")]
    [InlineData("day", "2026-12-08 01:10", "2026-12-08")]
    [InlineData("night", "2026-12-07 21:50", "2026-12-07")]
    [InlineData("night", "2026-12-08 06:20", "2026-12-07")]
    [InlineData("night", "2026-12-08 13:30", "2026-12-07")]
    [InlineData("night", "2026-12-08 14:30", "2026-12-08")]
    [InlineData("change", "2026-12-08 08:30", "2026-12-08")]
    [InlineData("change", "2026-12-08 05:00", "2026-12-07")]
    public void The_work_date_is_the_start_of_the_closest_duty_period(
        string kind,
        string local,
        string workDate
    )
    {
        var day = Shifts.Day();
        var night = Shifts.Overnight();
        var schedule = kind switch
        {
            "day" => Schedule(day),
            "night" => Schedule(night),
            _ => new PersonSchedule(
                new DateOnly(2026, 1, 1),
                null,
                [new(new DateOnly(2026, 1, 1), night), new(Monday.AddDays(1), day)],
                []
            ),
        };
        var at = DateTime.Parse(local, System.Globalization.CultureInfo.InvariantCulture);
        var instant = Instant(DateOnly.FromDateTime(at), TimeOnly.FromDateTime(at), Lisbon);

        Assert.Equal(
            DateOnly.Parse(workDate, System.Globalization.CultureInfo.InvariantCulture),
            schedule.WorkDate(instant, Lisbon)
        );
    }

    [Fact]
    [Trait("Req", "SHF-10")]
    public void A_check_out_at_23_55_on_31_december_stays_in_the_old_year()
    {
        var newYearsEve = new DateOnly(2026, 12, 31);
        var instant = Instant(newYearsEve, new TimeOnly(23, 55), NewYork);

        Assert.Equal(newYearsEve, Schedule(Shifts.Day()).WorkDate(instant, NewYork));
    }

    [Fact]
    [Trait("Req", "SHF-10")]
    public void Without_any_shift_the_work_date_is_the_local_date()
    {
        var schedule = new PersonSchedule(Monday, null, [], []);

        Assert.Equal(
            Monday,
            schedule.WorkDate(Instant(Monday, new TimeOnly(23, 0), NewYork), NewYork)
        );
    }

    [Fact]
    [Trait("Req", "SHF-11")]
    public void A_night_across_the_clock_change_counts_nine_real_hours()
    {
        var night = Shifts.Overnight();
        var saturday = new DateOnly(2026, 10, 31);
        PunchFact[] punches =
        [
            new(PunchKind.CheckIn, Instant(saturday, new TimeOnly(22, 0), NewYork)),
            new(PunchKind.CheckOut, Instant(saturday.AddDays(1), new TimeOnly(6, 0), NewYork)),
        ];
        var (from, to) = AttendanceRules.DutyPeriod(night, saturday, NewYork);

        Assert.Equal(540, AttendanceRules.WorkedMinutes(punches));
        Assert.Equal(TimeSpan.FromHours(9), to - from);
    }

    [Fact]
    [Trait("Req", "SHF-11")]
    public void A_skipped_local_time_moves_forward_and_a_repeated_one_takes_the_earlier_instant()
    {
        var skipped = AttendanceRules.LocalInstant(
            new DateOnly(2026, 3, 8),
            new TimeOnly(2, 30),
            NewYork
        );
        var repeated = AttendanceRules.LocalInstant(
            new DateOnly(2026, 11, 1),
            new TimeOnly(1, 30),
            NewYork
        );

        Assert.Equal(
            DateTimeOffset.Parse(
                "2026-03-08T07:30:00Z",
                System.Globalization.CultureInfo.InvariantCulture
            ),
            skipped
        );
        Assert.Equal(
            DateTimeOffset.Parse(
                "2026-11-01T05:30:00Z",
                System.Globalization.CultureInfo.InvariantCulture
            ),
            repeated
        );
    }

    [Fact]
    [Trait("Req", "SHF-21")]
    public void The_shift_in_force_follows_the_latest_change_on_or_before_the_date()
    {
        var standard = Shifts.Day("Standard");
        var early = Shifts.Day("Early");
        var lina = new PersonSchedule(
            new DateOnly(2026, 1, 5),
            new DateOnly(2026, 12, 31),
            [
                new(new DateOnly(2026, 1, 5), standard),
                new(new DateOnly(2026, 3, 16), early),
                new(new DateOnly(2026, 4, 6), standard),
            ],
            []
        );

        Assert.Null(lina.ShiftOn(new DateOnly(2026, 1, 4)));
        Assert.Same(standard, lina.ShiftOn(new DateOnly(2026, 3, 15)));
        Assert.Same(early, lina.ShiftOn(new DateOnly(2026, 3, 20)));
        Assert.Same(standard, lina.ShiftOn(new DateOnly(2026, 4, 6)));
        Assert.Null(lina.ShiftOn(new DateOnly(2027, 1, 1)));
    }

    [Fact]
    [Trait("Req", "SHF-05")]
    public void A_shift_change_moves_the_weekend_from_its_date()
    {
        var sundayToThursday = Shifts.Day("Sun-Thu", [0, 1, 2, 3, 4]);
        var mondayToFriday = Shifts.Day("Mon-Fri");
        var change = new DateOnly(2026, 11, 16);
        var schedule = new PersonSchedule(
            new DateOnly(2026, 1, 1),
            null,
            [new(new DateOnly(2026, 1, 1), sundayToThursday), new(change, mondayToFriday)],
            []
        );
        var later = new DateOnly(2026, 12, 1);

        AttendanceStatus On(DateOnly d) => Calculate(d, [], schedule.ShiftOn(d)!, later).Status;

        Assert.Equal(AttendanceStatus.Weekend, On(new DateOnly(2026, 11, 13)));
        Assert.Equal(AttendanceStatus.Absent, On(new DateOnly(2026, 11, 15)));
        Assert.Equal(AttendanceStatus.Weekend, On(new DateOnly(2026, 11, 22)));
        Assert.Equal(AttendanceStatus.Absent, On(new DateOnly(2026, 11, 20)));
    }

    [Fact]
    [Trait("Req", "SHF-33")]
    public void The_holiday_with_the_highest_multiplier_wins()
    {
        var standard = Shifts.Day("Standard");
        var other = Shifts.Day("Other");
        var christmas = new DateOnly(2026, 12, 25);
        var stAnthony = new DateOnly(2026, 6, 13);
        LinkedHoliday[] holidays =
        [
            new(standard.Id, Guid.NewGuid(), christmas, "Christmas Day", 1.5m, "Company holidays"),
            new(standard.Id, Guid.NewGuid(), christmas, "Christmas", 2m, "Lisbon office"),
            new(standard.Id, Guid.NewGuid(), stAnthony, "St Anthony's Day", 2m, "Lisbon office"),
            new(other.Id, Guid.NewGuid(), christmas, "Christmas Day", 1.5m, "Company holidays"),
        ];

        var onStandard = Schedule(standard, holidays);
        var onOther = Schedule(other, holidays);

        Assert.Equal(("Christmas", 2m), Pair(onStandard.HolidayOn(christmas)));
        Assert.Equal(("St Anthony's Day", 2m), Pair(onStandard.HolidayOn(stAnthony)));
        Assert.Equal(("Christmas Day", 1.5m), Pair(onOther.HolidayOn(christmas)));
        Assert.Null(onOther.HolidayOn(stAnthony));
    }

    [Fact]
    [Trait("Req", "SHF-33")]
    public void On_equal_multipliers_the_set_whose_name_sorts_first_wins()
    {
        var shift = Shifts.Day();
        LinkedHoliday[] holidays =
        [
            new(shift.Id, Guid.NewGuid(), Monday, "From B", 1m, "beta set"),
            new(shift.Id, Guid.NewGuid(), Monday, "From A", 1m, "Alpha set"),
        ];

        Assert.Equal("From A", Schedule(shift, holidays).HolidayOn(Monday)!.Name);
    }

    [Theory]
    [Trait("Req", "ATT-05")]
    [InlineData("in 09:00", true)]
    [InlineData("in 09:00, out 17:00", true)]
    [InlineData("in 09:00, out 12:00, in 13:00", true)]
    [InlineData("out 17:00", false)]
    [InlineData("in 09:00, in 10:00", false)]
    [InlineData("in 09:00, out 09:00", false)]
    [InlineData("", true)]
    public void Punches_alternate_from_a_check_in_at_increasing_times(string punches, bool valid)
    {
        var facts = punches
            .Split(", ", StringSplitOptions.RemoveEmptyEntries)
            .Select(p =>
            {
                var parts = p.Split(' ');
                return new PunchFact(
                    string.Equals(parts[0], "in", StringComparison.Ordinal)
                        ? PunchKind.CheckIn
                        : PunchKind.CheckOut,
                    Instant(
                        Monday,
                        TimeOnly.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture),
                        NewYork
                    )
                );
            })
            .ToList();

        Assert.Equal(valid, AttendanceRules.IsValidSequence(facts));
    }

    [Fact]
    [Trait("Req", "ATT-60")]
    public void A_range_defaults_to_30_days_and_is_clamped_to_the_employment_and_today()
    {
        var today = new DateOnly(2026, 12, 6);
        var november = (new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        Assert.Equal(
            new DateRange(new DateOnly(2026, 11, 7), today),
            AttendanceRules.ClampRange(null, null, new DateOnly(2020, 1, 1), null, today)
        );
        Assert.Equal(
            new DateRange(new DateOnly(2026, 11, 18), november.Item2),
            AttendanceRules.ClampRange(
                november.Item1,
                november.Item2,
                new DateOnly(2026, 11, 18),
                null,
                today
            )
        );
        Assert.Equal(
            new DateRange(november.Item1, new DateOnly(2026, 11, 20)),
            AttendanceRules.ClampRange(
                november.Item1,
                november.Item2,
                new DateOnly(2020, 1, 1),
                new DateOnly(2026, 11, 20),
                today
            )
        );
        Assert.Equal(
            new DateRange(new DateOnly(2026, 12, 1), today),
            AttendanceRules.ClampRange(
                new DateOnly(2026, 12, 1),
                new DateOnly(2026, 12, 31),
                new DateOnly(2020, 1, 1),
                null,
                today
            )
        );
    }

    [Theory]
    [Trait("Req", "ATT-60")]
    [InlineData("2026-01-01", "2027-01-02", "to")]
    [InlineData("2026-12-02", "2026-12-01", "from")]
    public void A_range_longer_than_366_days_or_reversed_is_refused(
        string from,
        string to,
        string field
    )
    {
        var refused = Assert.Throws<InvalidRequestException>(() =>
            AttendanceRules.Requested(
                DateOnly.Parse(from, System.Globalization.CultureInfo.InvariantCulture),
                DateOnly.Parse(to, System.Globalization.CultureInfo.InvariantCulture),
                new DateOnly(2027, 6, 1)
            )
        );

        Assert.Equal(field, refused.Field);
    }

    [Fact]
    [Trait("Req", "ATT-60")]
    public void A_range_of_exactly_366_days_is_accepted()
    {
        var range = AttendanceRules.Requested(
            new DateOnly(2026, 1, 1),
            new DateOnly(2027, 1, 1),
            new DateOnly(2027, 6, 1)
        );

        Assert.Equal(366, range.Dates().Count());
    }

    // November 2026 for Omar (ATT-31): Mon-Fri, holiday on the 26th, full leave on 9 and 10,
    // morning leave on the 18th with 4 h 20 worked, one half day, one absence, 15 present.
    private static AttendanceSummary NovemberSummary(bool forgotten)
    {
        var shift = Shifts.Day();
        var holiday = new HolidayFact(Guid.NewGuid(), "Thanksgiving", 1m);
        var current = new DateOnly(2026, 12, 6);
        var working = new DateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30))
            .Dates()
            .ToList();
        var regular = working
            .Where(d => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            .Where(d => d.Day is not (9 or 10 or 18 or 26))
            .ToList();
        var halfDay = regular[15];
        var absent = regular[16];
        var incomplete = forgotten ? regular[0] : (DateOnly?)null;

        var days = working.Select(d =>
            d.Day switch
            {
                _ when d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday => Calculate(
                    d,
                    [],
                    shift,
                    current
                ),
                26 => Calculate(d, [], shift, current, holiday),
                9 or 10 => Calculate(d, [], shift, current, leave: LeavePortion.Full),
                18 => Calculate(
                    d,
                    Punches(d, "13:00-17:20"),
                    shift,
                    current,
                    leave: LeavePortion.Morning
                ),
                _ when d == halfDay => Calculate(d, Punches(d, "09:00-14:00"), shift, current),
                _ when d == absent => Calculate(d, [], shift, current),
                _ when d == incomplete => Calculate(d, Punches(d, "09:00-"), shift, current),
                _ => Calculate(d, Punches(d, "09:00-17:00"), shift, current),
            }
        );
        return AttendanceRules.Summarize(days, current);
    }

    private static (string, decimal)? Pair(HolidayFact? h) =>
        h is null ? null : (h.Name, h.Multiplier);

    private static DayResult Calculate(
        DateOnly date,
        IReadOnlyList<PunchFact> punches,
        Shift shift,
        DateOnly current,
        HolidayFact? holiday = null,
        LeavePortion leave = LeavePortion.None
    ) => AttendanceRules.Day(date, punches, shift, holiday, leave, employed: true, current)!;

    private static PersonSchedule Schedule(
        Shift shift,
        IEnumerable<LinkedHoliday>? holidays = null
    ) =>
        new(new DateOnly(2026, 1, 1), null, [new(new DateOnly(2026, 1, 1), shift)], holidays ?? []);

    // "09:00-12:00,13:00-" on a date in UTC, where an empty end leaves the check-in open.
    private static List<PunchFact> Punches(DateOnly date, string pairs)
    {
        var punches = new List<PunchFact>();
        foreach (var pair in pairs.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var times = pair.Split('-');
            punches.Add(
                new PunchFact(PunchKind.CheckIn, Instant(date, Time(times[0]), TimeZoneInfo.Utc))
            );
            if (times[1].Length > 0)
            {
                punches.Add(
                    new PunchFact(
                        PunchKind.CheckOut,
                        Instant(date, Time(times[1]), TimeZoneInfo.Utc)
                    )
                );
            }
        }

        return punches;
    }

    private static decimal Number(string text) =>
        decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    private static TimeOnly Time(string text) =>
        TimeOnly.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    private static DateTimeOffset Instant(DateOnly date, TimeOnly time, TimeZoneInfo zone) =>
        AttendanceRules.LocalInstant(date, time, zone);

    private static PunchFact In(string instant) =>
        new(
            PunchKind.CheckIn,
            DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture)
        );

    private static PunchFact Out(string instant) =>
        new(
            PunchKind.CheckOut,
            DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture)
        );

    private static class Shifts
    {
        public static Shift Day(string name = "Day", int[]? days = null, int allowance = 0) =>
            Make(name, new TimeOnly(9, 0), new TimeOnly(17, 0), days, allowance);

        public static Shift Day(int allowance) => Day("Day", null, allowance);

        public static Shift Overnight() =>
            Make("Night", new TimeOnly(22, 0), new TimeOnly(6, 0), null, 0);

        private static Shift Make(
            string name,
            TimeOnly start,
            TimeOnly end,
            int[]? days,
            int allowance
        )
        {
            var shift = new Shift(name, start, end, 480, 240, days ?? [1, 2, 3, 4, 5]);
            shift.Change(
                name,
                "",
                default,
                start,
                end,
                480,
                240,
                allowance,
                days ?? [1, 2, 3, 4, 5]
            );
            return shift;
        }
    }
}

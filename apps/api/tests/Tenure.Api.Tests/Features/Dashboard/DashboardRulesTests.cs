using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Dashboard;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Tests.Features.Dashboard;

[Trait("Kind", "Unit")]
public sealed class DashboardRulesTests
{
    private static DateOnly D(string text) => DateOnly.Parse(text, null);

    [Fact]
    [Trait("Req", "DASH-14")]
    public void The_celebration_window_is_the_15_dates_around_today()
    {
        var dates = DashboardRules.CelebrationDates(D("2026-12-29"));

        Assert.Equal(15, dates.Count);
        Assert.Equal(D("2026-12-22"), dates[0]);
        Assert.Equal(D("2027-01-05"), dates[^1]);
    }

    // The worked example of DASH-14 and DASH-15, and the edge case "today is 2 January".
    [Theory]
    [Trait("Req", "DASH-14")]
    [InlineData("2026-12-29", "1990-01-03", "2027-01-03")]
    [InlineData("2027-02-26", "2000-02-29", "2027-02-28")]
    [InlineData("2028-02-26", "2000-02-29", "2028-02-29")]
    [InlineData("2027-01-02", "1985-12-30", "2026-12-30")]
    [InlineData("2027-03-10", "1990-03-10", "2027-03-10")]
    [InlineData("2027-03-10", "1990-03-17", "2027-03-17")]
    [InlineData("2027-03-10", "1990-03-03", "2027-03-03")]
    public void A_birth_date_matches_its_date_in_the_window(
        string today,
        string birth,
        string expected
    )
    {
        var dates = DashboardRules.CelebrationDates(D(today));

        Assert.Equal(D(expected), DashboardRules.MatchingDate(D(birth), dates));
    }

    [Theory]
    [Trait("Req", "DASH-14")]
    [InlineData("2027-03-10", "1990-03-18")]
    [InlineData("2027-03-10", "1990-03-02")]
    public void A_birth_date_outside_the_window_does_not_match(string today, string birth)
    {
        var dates = DashboardRules.CelebrationDates(D(today));

        Assert.Null(DashboardRules.MatchingDate(D(birth), dates));
    }

    [Fact]
    [Trait("Req", "DASH-14")]
    public void The_28th_of_february_does_not_also_match_a_29th_in_a_leap_year()
    {
        var dates = DashboardRules.CelebrationDates(D("2028-02-26"));

        Assert.Null(DashboardRules.MatchingDate(D("2000-02-28"), [D("2028-02-29")]));
        Assert.Equal(D("2028-02-28"), DashboardRules.MatchingDate(D("2000-02-28"), dates));
    }

    [Theory]
    [Trait("Req", "DASH-15")]
    [InlineData("2026-01-02", "2027-01-02", 1)]
    [InlineData("2024-03-12", "2027-03-12", 3)]
    [InlineData("2026-12-20", "2026-12-20", null)]
    public void An_anniversary_needs_a_full_year_of_service(
        string joining,
        string date,
        int? expected
    )
    {
        Assert.Equal(expected, DashboardRules.AnniversaryYears(D(joining), D(date)));
    }

    [Fact]
    [Trait("Req", "DASH-15")]
    public void The_worked_example_lists_the_one_year_anniversary_and_not_the_new_joiner()
    {
        var dates = DashboardRules.CelebrationDates(D("2026-12-29"));

        var oneYear = DashboardRules.MatchingDate(D("2026-01-02"), dates);
        Assert.Equal(D("2027-01-02"), oneYear);
        Assert.Equal(1, DashboardRules.AnniversaryYears(D("2026-01-02"), oneYear!.Value));

        // Joined 20 December 2026: outside the window, and 0 years on that date anyway.
        Assert.Null(DashboardRules.MatchingDate(D("2026-12-20"), dates));
    }

    [Theory]
    [Trait("Req", "DASH-12")]
    [InlineData("2027-02-24", true)]
    [InlineData("2027-02-23", false)]
    [InlineData("2027-03-24", true)]
    [InlineData("2027-03-25", false)]
    public void The_dashboard_window_is_14_days_each_side(string date, bool inside)
    {
        Assert.Equal(
            inside,
            DashboardRules.IsWithinWindow(
                D(date),
                D("2027-03-10"),
                DashboardRules.DashboardWindowDays
            )
        );
    }

    [Theory]
    [Trait("Req", "DASH-10")]
    [InlineData(true, true, Registration.Registered)]
    [InlineData(true, false, Registration.Registered)]
    [InlineData(false, true, Registration.YetToRegister)]
    [InlineData(false, false, Registration.NotInvited)]
    public void Head_count_buckets(bool activated, bool openInvitation, Registration expected)
    {
        Assert.Equal(expected, DashboardRules.RegistrationOf(activated, openInvitation));
    }

    public static TheoryData<WorkDayKind, DayHalf[], PunchKind[], TeamDay> Labels =>
        new()
        {
            // A holiday wins over leave and punches.
            {
                WorkDayKind.Holiday,
                [DayHalf.Morning, DayHalf.Afternoon],
                [PunchKind.CheckIn],
                new TeamDay(TeamDayStatus.Holiday, null, null)
            },
            {
                WorkDayKind.Working,
                [DayHalf.Morning, DayHalf.Afternoon],
                [],
                new TeamDay(TeamDayStatus.OnLeave, null, null)
            },
            {
                WorkDayKind.Working,
                [DayHalf.Morning],
                [PunchKind.CheckIn],
                new TeamDay(TeamDayStatus.HalfDayLeave, DayHalf.Morning, TeamDayStatus.CheckedIn)
            },
            {
                WorkDayKind.Working,
                [DayHalf.Afternoon],
                [PunchKind.CheckIn, PunchKind.CheckOut],
                new TeamDay(TeamDayStatus.HalfDayLeave, DayHalf.Afternoon, TeamDayStatus.CheckedOut)
            },
            {
                WorkDayKind.Working,
                [DayHalf.Afternoon],
                [],
                new TeamDay(
                    TeamDayStatus.HalfDayLeave,
                    DayHalf.Afternoon,
                    TeamDayStatus.NotCheckedIn
                )
            },
            {
                WorkDayKind.Weekend,
                [],
                [PunchKind.CheckIn],
                new TeamDay(TeamDayStatus.Weekend, null, null)
            },
            {
                WorkDayKind.Working,
                [],
                [PunchKind.CheckIn, PunchKind.CheckOut, PunchKind.CheckIn],
                new TeamDay(TeamDayStatus.CheckedIn, null, null)
            },
            {
                WorkDayKind.Working,
                [],
                [PunchKind.CheckIn, PunchKind.CheckOut],
                new TeamDay(TeamDayStatus.CheckedOut, null, null)
            },
            { WorkDayKind.Working, [], [], new TeamDay(TeamDayStatus.NotCheckedIn, null, null) },
        };

    [Theory]
    [Trait("Req", "DASH-31")]
    [MemberData(nameof(Labels))]
    public void Team_labels_follow_their_order(
        WorkDayKind kind,
        DayHalf[] leave,
        PunchKind[] punches,
        TeamDay expected
    )
    {
        Assert.Equal(expected, DashboardRules.TodayOf(kind, leave, punches));
    }

    [Theory]
    [Trait("Req", "DASH-31")]
    [InlineData(null, null)]
    [InlineData("2027-03-09", null)]
    [InlineData("2027-03-10", "2027-03-10")]
    [InlineData("2027-04-09", "2027-04-09")]
    [InlineData("2027-04-10", null)]
    public void Leaving_on_shows_within_the_next_30_days(string? end, string? expected)
    {
        Assert.Equal(
            expected is null ? null : D(expected),
            DashboardRules.LeavingOn(end is null ? null : D(end), D("2027-03-10"))
        );
    }
}

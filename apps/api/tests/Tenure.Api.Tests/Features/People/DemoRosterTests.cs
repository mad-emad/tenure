using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.People;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// The roster's dates count the seeded holidays as non-working days (09-demo.md §1, §5.2). T is
/// a Thursday, so Community Day (T+4) is the next Monday.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class DemoRosterTests
{
    private static readonly DateOnly Thursday = new(2027, 1, 7);
    private static readonly DemoCalendar Calendar = new(Thursday);

    [Fact]
    [Trait("Req", "SEED-02")]
    public void Wd_plus_n_skips_the_weekend_and_the_holiday()
    {
        Assert.Equal(
            [new(2027, 1, 8), new(2027, 1, 12), new DateOnly(2027, 1, 15)],
            [Calendar.After(1), Calendar.After(2), Calendar.After(5)]
        );
        Assert.Equal(new DateOnly(2027, 1, 6), Calendar.Before(1));
    }

    [Fact]
    [Trait("Req", "SEED-02")]
    public void The_invited_person_starts_on_the_first_working_day_after_a_holiday_monday()
    {
        var thandiwe = DemoRoster.People.Single(p => p.Number == DemoRoster.InvitedNumber);

        Assert.Equal(new DateOnly(2027, 1, 12), DemoRoster.JoiningDate(thandiwe, Calendar));
    }

    [Theory]
    [Trait("Req", "SEED-02")]
    [InlineData(2027, 1, 11, true)] // Community Day itself
    [InlineData(2027, 1, 9, true)] // a Saturday
    [InlineData(2027, 1, 12, false)]
    public void A_holiday_or_a_weekend_day_is_not_a_working_day(
        int year,
        int month,
        int day,
        bool off
    )
    {
        Assert.Equal(!off, Calendar.IsWorkingDay(new DateOnly(year, month, day)));
    }
}

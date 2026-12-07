using System.Globalization;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Local date and time to instant across daylight-saving changes
/// (02-rules/shifts-and-holidays.md SHF-11): a skipped time moves forward by the real gap, and a
/// repeated time takes its earlier occurrence.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class OrgClockTests
{
    // Clocks go forward one hour on 2026-03-08 at 02:00 and back on 2026-11-01 at 02:00.
    private static readonly TimeZoneInfo NewYork = OrgClock.Resolve("America/New_York");

    // Clocks go forward half an hour on 2026-10-04 at 02:00 (+10:30 to +11:00) and back on
    // 2026-04-05 at 02:00, so a fixed hour is the wrong gap.
    private static readonly TimeZoneInfo LordHowe = OrgClock.Resolve("Australia/Lord_Howe");

    [Theory]
    [Trait("Req", "SHF-11")]
    [InlineData("America/New_York", "2026-03-08", "01:59", "2026-03-08T06:59:00Z")]
    [InlineData("America/New_York", "2026-03-08", "02:00", "2026-03-08T07:00:00Z")]
    [InlineData("America/New_York", "2026-03-08", "02:30", "2026-03-08T07:30:00Z")]
    [InlineData("America/New_York", "2026-03-08", "03:00", "2026-03-08T07:00:00Z")]
    [InlineData("Australia/Lord_Howe", "2026-10-04", "02:15", "2026-10-03T15:45:00Z")]
    [InlineData("Australia/Lord_Howe", "2026-10-04", "02:45", "2026-10-03T15:45:00Z")]
    public void A_skipped_local_time_moves_forward_by_the_real_gap(
        string zone,
        string date,
        string time,
        string expected
    ) => Assert.Equal(Utc(expected), Instant(zone, date, time));

    [Theory]
    [Trait("Req", "SHF-11")]
    [InlineData("America/New_York", "2026-11-01", "01:30", "2026-11-01T05:30:00Z")]
    [InlineData("America/New_York", "2026-11-01", "02:00", "2026-11-01T07:00:00Z")]
    [InlineData("Australia/Lord_Howe", "2026-04-05", "01:45", "2026-04-04T14:45:00Z")]
    public void A_repeated_local_time_takes_its_earlier_occurrence(
        string zone,
        string date,
        string time,
        string expected
    ) => Assert.Equal(Utc(expected), Instant(zone, date, time));

    [Fact]
    [Trait("Req", "SHF-11")]
    public void A_duty_period_across_a_change_counts_the_real_elapsed_time()
    {
        var spring = new DateOnly(2026, 3, 8);
        var autumn = new DateOnly(2026, 4, 5);

        var shortNight =
            OrgClock.ToInstant(spring, new TimeOnly(6, 0), NewYork)
            - OrgClock.ToInstant(spring, new TimeOnly(0, 0), NewYork);
        var longNight =
            OrgClock.ToInstant(autumn, new TimeOnly(6, 0), LordHowe)
            - OrgClock.ToInstant(autumn, new TimeOnly(0, 0), LordHowe);

        Assert.Equal(TimeSpan.FromHours(5), shortNight);
        Assert.Equal(TimeSpan.FromHours(6.5), longNight);
    }

    private static DateTimeOffset Instant(string zone, string date, string time) =>
        OrgClock.ToInstant(
            DateOnly.Parse(date, CultureInfo.InvariantCulture),
            TimeOnly.Parse(time, CultureInfo.InvariantCulture),
            OrgClock.Resolve(zone)
        );

    private static DateTimeOffset Utc(string instant) =>
        DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);
}

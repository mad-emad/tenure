using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.Activity;

namespace Tenure.Api.Tests.Features.Activity;

[Trait("Kind", "Unit")]
public sealed class ActivityRulesTests
{
    [Fact]
    [Trait("Req", "DASH-16")]
    public void Sign_in_at_23_30_local_that_is_next_day_utc_counts_on_the_local_day()
    {
        // America/New_York is UTC-5 in winter: 2027-01-10 23:30 EST = 2027-01-11 04:30 UTC.
        var tz = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        DateOnly ToLocal(DateTimeOffset instant) =>
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, tz).DateTime);

        var today = new DateOnly(2027, 1, 11);
        var lateEst = new DateTimeOffset(2027, 1, 11, 4, 30, 0, TimeSpan.Zero); // Jan 10 23:30 EST
        var morningEst = new DateTimeOffset(2027, 1, 11, 14, 0, 0, TimeSpan.Zero); // Jan 11 09:00 EST
        var outside = new DateTimeOffset(2027, 1, 4, 15, 0, 0, TimeSpan.Zero); // Jan 4 (8 days ago)

        var summary = ActivityRules.SummarizeSignIns(
            [lateEst, lateEst, morningEst, outside],
            today,
            ToLocal,
            new Dictionary<DateOnly, OrgDay>
            {
                [new DateOnly(2027, 1, 9)] = new(0, DayOff.Weekend),
                [new DateOnly(2027, 1, 10)] = new(4, null),
            }
        );

        Assert.Equal(7, summary.Days.Count);
        Assert.Equal(new DateOnly(2027, 1, 5), summary.Days[0].Date);
        Assert.Equal(today, summary.Days[^1].Date);
        Assert.Equal(3, summary.Total);
        Assert.Equal(2, summary.Days.Single(d => d.Date == new DateOnly(2027, 1, 10)).Count);
        Assert.Equal(1, summary.Days.Single(d => d.Date == new DateOnly(2027, 1, 11)).Count);
        Assert.Equal(4, summary.Days.Single(d => d.Date == new DateOnly(2027, 1, 10)).Absent);
        Assert.Equal(0, summary.Days[^1].Absent);
        Assert.Equal(
            DayOff.Weekend,
            summary.Days.Single(d => d.Date == new DateOnly(2027, 1, 9)).DayOff
        );
        Assert.Null(summary.Days.Single(d => d.Date == new DateOnly(2027, 1, 10)).DayOff);
    }

    [Fact]
    [Trait("Req", "ACT-05")]
    public void Parses_standard_and_sensitive_field_changes_and_filters_pay_fields()
    {
        const string json =
            """[{"field":"jobTitle","from":"Engineer","to":"Senior Engineer"},{"field":"basicSalary"},{"field":"phone"}]""";

        var all = ActivityRules.ParseChanges(json, includePayFields: true);
        Assert.Equal(3, all.Count);
        Assert.False(all[0].Sensitive);
        Assert.Equal("Engineer", all[0].From);
        Assert.Equal("Senior Engineer", all[0].To);
        Assert.True(all[1].Sensitive);
        Assert.Null(all[1].From);
        Assert.Null(all[1].To);

        var withoutPay = ActivityRules.ParseChanges(json, includePayFields: false);
        Assert.Equal(
            ["jobTitle", "phone"],
            withoutPay.Select(c => c.Field),
            StringComparer.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "ACT-07")]
    public void Recognizes_compensation_actions_and_entities()
    {
        Assert.True(ActivityRules.IsCompensationEvent("compensation.updated", "Employee"));
        Assert.True(
            ActivityRules.IsCompensationEvent(
                "employee.compensation-permission-granted",
                "Employee"
            )
        );
        Assert.True(
            ActivityRules.IsCompensationEvent("salary-component.created", "SalaryComponent")
        );
        Assert.False(ActivityRules.IsCompensationEvent("employee.updated", "Employee"));
    }
}

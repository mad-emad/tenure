using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.Leave;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Tests.Features.Leave;

[Trait("Kind", "Unit")]
public sealed class LeaveRulesTests
{
    private static readonly PolicyTerms Annual = new(
        24m,
        AccrualFrequency.Yearly,
        GrantTiming.StartOfPeriod,
        ResetFrequency.Yearly,
        5m,
        0,
        WaitingPeriodUnit.Days,
        new DateOnly(2020, 1, 1),
        null
    );

    [Theory]
    [InlineData(2, 10, 0, "21.5")]
    [InlineData(7, 1, 0, "12")]
    [InlineData(7, 1, 3, "6")]
    [InlineData(12, 31, 0, "0")]
    public void Yearly_grant_prorates_and_rounds_to_the_nearest_half_day(
        int month,
        int day,
        int wait,
        string amount
    )
    {
        var end = new DateOnly(2026, 12, 31);
        var start = new DateOnly(2026, month, day);
        var terms = Annual with { WaitingValue = wait, WaitingUnit = WaitingPeriodUnit.Months };
        var window = Assert.IsType<Eligibility>(
            LeaveRules.EligibilityOf(terms, new EmploymentWindow(start, null))
        );
        var grants = LeaveRules.Grants(terms, window, end);
        Assert.Equal(
            decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture),
            grants.Sum(grant => grant.Amount)
        );
    }

    [Fact]
    public void Monthly_grants_have_no_drift_and_december_balances_the_year()
    {
        var monthly = Annual with
        {
            Entitlement = 20m,
            Accrual = AccrualFrequency.Monthly,
            Timing = GrantTiming.EndOfPeriod,
            Reset = ResetFrequency.Never,
        };
        var employment = new EmploymentWindow(new(2026, 2, 20), null);
        var window = LeaveRules.EligibilityOf(monthly, employment)!;
        var actual = LeaveRules.Grants(monthly, window, new(2026, 5, 10));
        Assert.Equal([0.5m, 1.67m, 1.67m], actual.Select(grant => grant.Amount));
        Assert.Equal(new DateOnly(2026, 2, 28), actual[0].Date);
        Assert.Equal(1.63m, LeaveRules.FullGrant(monthly, 12));
        Assert.Equal(
            20m,
            Enumerable.Range(1, 12).Sum(month => LeaveRules.FullGrant(monthly, month))
        );
        Assert.Equal(
            new DateOnly(2026, 2, 28),
            LeaveRules.AddPeriod(new(2026, 1, 31), 1, WaitingPeriodUnit.Months)
        );
    }

    [Fact]
    public void Reset_runs_before_the_new_grant_and_future_requests_reserve_balance()
    {
        var employment = new EmploymentWindow(new(2025, 3, 10), null);
        var today = new DateOnly(2026, 6, 15);
        LiveDay[] days =
        [
            new(Guid.NewGuid(), new(2025, 5, 1), 12m, true),
            new(Guid.NewGuid(), new(2026, 6, 1), 8m, true),
            new(Guid.NewGuid(), new(2026, 7, 13), 3m, true),
            new(Guid.NewGuid(), new(2026, 8, 10), 2m, false),
        ];
        var figures = LeaveRules.Figures(Annual, employment, null, days, today);
        Assert.Equal(
            (5m, 24m, 8m, 21m, 3m, 2m, 16m),
            (
                figures.CarriedForward,
                figures.Granted,
                figures.Taken,
                figures.Balance,
                figures.Booked,
                figures.Waiting,
                figures.AvailableNow
            )
        );
        var line = Assert.Single(
            LeaveRules.Ledger(Annual, employment, null, days, today, withWaiting: false),
            entry => entry.Kind == LeaveLedgerKind.Reset
        );
        Assert.Equal(-2.5m, line.Amount);
    }

    [Fact]
    public void Preview_counts_only_working_halves_and_retains_skipped_reasons()
    {
        var thursday = new DateOnly(2026, 12, 24);
        var holiday = Guid.NewGuid();
        var monday = thursday.AddDays(4);
        WorkDay[] calendar =
        [
            new(thursday, WorkDayKind.Working, null),
            new(thursday.AddDays(1), WorkDayKind.Holiday, holiday),
            new(thursday.AddDays(2), WorkDayKind.Weekend, null),
            new(thursday.AddDays(3), WorkDayKind.Weekend, null),
            new(monday, WorkDayKind.Working, null),
        ];
        var plan = LeaveRules.Plan(
            calendar,
            new(thursday, null),
            new Dictionary<DateOnly, DayHalf> { [monday] = DayHalf.Afternoon }
        );
        Assert.Equal(1.5m, plan.Total);
        Assert.Equal(holiday, plan.Uncounted[0].HolidayId);
        Assert.Equal(DayHalf.Afternoon, Assert.Single(plan.Days[1].Halves));
        Assert.Equal(0m, LeaveRules.Cost(2, isWorkingDay: false));
    }

    [Fact]
    public void A_leave_end_does_not_prorate_a_grant_that_has_already_arrived()
    {
        var employment = new EmploymentWindow(new(2025, 9, 1), new(2026, 6, 30));
        var year = new DateOnly(2026, 12, 31);
        var window = LeaveRules.EligibilityOf(Annual, employment)!;
        Assert.Equal(
            24m,
            Assert
                .Single(LeaveRules.Grants(Annual, window, year), row => row.Date.Year == 2026)
                .Amount
        );
        var delayed = Annual with { Timing = GrantTiming.EndOfPeriod };
        Assert.DoesNotContain(LeaveRules.Grants(delayed, window, year), row =>
            row.Date.Year == 2026
        );
    }

    [Fact]
    public void Balance_checks_use_the_first_shortfall_before_the_next_year_grant()
    {
        var today = new DateOnly(2026, 12, 1);
        var employment = new EmploymentWindow(new(2026, 1, 1), null);
        var last = new DateOnly(2027, 1, 4);
        var request = Guid.NewGuid();
        LiveDay[] days =
        [
            new(request, new(2026, 12, 30), 1m, false),
            new(request, new(2026, 12, 31), 1m, false),
            new(request, last, 1m, false),
        ];
        var enough = LeaveRules.Ledger(
            Annual,
            employment,
            new BalanceStatement(2m, today),
            days,
            last,
            withWaiting: true
        );
        Assert.Null(LeaveRules.FirstShortfall(enough, today, last));
        Assert.Equal(23m, LeaveRules.BalanceAt(enough, last));
        var shortLedger = LeaveRules.Ledger(
            Annual,
            employment,
            new BalanceStatement(1m, today),
            days,
            last,
            withWaiting: true
        );
        Assert.Equal(
            new Shortfall(new(2026, 12, 31), 1m),
            LeaveRules.FirstShortfall(shortLedger, today, last)
        );
    }

    [Fact]
    public void Future_monthly_grants_cover_a_june_request_while_available_now_stays_current()
    {
        // LEAVE-62 worked example: Noah on Flex days (18/yr monthly, StartOfPeriod, Reset Never).
        var flex = Annual with
        {
            Entitlement = 18m,
            Accrual = AccrualFrequency.Monthly,
            Reset = ResetFrequency.Never,
            Cap = null,
        };
        var today = new DateOnly(2026, 3, 5);
        var employment = new EmploymentWindow(new(2026, 1, 1), null);
        var request = Guid.NewGuid();
        LiveDay[] days =
        [
            new(request, new(2026, 6, 8), 1m, false),
            new(request, new(2026, 6, 9), 1m, false),
            new(request, new(2026, 6, 10), 1m, false),
        ];
        var adjustment = new BalanceStatement(1m, today);
        var projected = LeaveRules.Ledger(
            flex,
            employment,
            adjustment,
            days,
            new(2026, 6, 10),
            withWaiting: true
        );
        Assert.Null(LeaveRules.FirstShortfall(projected, today, new(2026, 6, 10)));
        Assert.Equal(2.5m, LeaveRules.BalanceAt(projected, new(2026, 6, 10)));
        var figures = LeaveRules.Figures(flex, employment, adjustment, days, today);
        Assert.Equal(1m, figures.AvailableNow);
    }

    [Fact]
    public void Waiting_period_clamping_and_reset_modes_match_the_spec_examples()
    {
        // LEAVE-22 edge case: 2026-01-31 + 1 month => 2026-02-28 (307 days => 20.0).
        var waited = Annual with { WaitingValue = 1, WaitingUnit = WaitingPeriodUnit.Months };
        var window = LeaveRules.EligibilityOf(
            waited,
            new EmploymentWindow(new(2026, 1, 31), null)
        )!;
        Assert.Equal(new DateOnly(2026, 2, 28), window.Start);
        Assert.Equal(
            20m,
            Assert.Single(LeaveRules.Grants(waited, window, new(2026, 12, 31))).Amount
        );

        // LEAVE-30: Reset Never carries all 7.5 days + 24 => 31.5; Yearly with no cap => 24.0.
        var employment = new EmploymentWindow(new(2025, 3, 10), null);
        LiveDay[] taken = [new(Guid.NewGuid(), new(2025, 5, 1), 12m, true)];
        var jan = new DateOnly(2026, 1, 1);
        Assert.Equal(
            31.5m,
            LeaveRules.BalanceAt(
                LeaveRules.Ledger(
                    Annual with
                    {
                        Reset = ResetFrequency.Never,
                        Cap = null,
                    },
                    employment,
                    null,
                    taken,
                    jan,
                    withWaiting: false
                ),
                jan
            )
        );
        Assert.Equal(
            24m,
            LeaveRules.BalanceAt(
                LeaveRules.Ledger(
                    Annual with
                    {
                        Cap = null,
                    },
                    employment,
                    null,
                    taken,
                    jan,
                    withWaiting: false
                ),
                jan
            )
        );
    }
}

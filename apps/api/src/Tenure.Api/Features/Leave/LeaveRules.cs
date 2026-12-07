using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Leave;

/// <summary>The terms of a paid policy that a balance is computed from (LEAVE-02, LEAVE-33).</summary>
public sealed record PolicyTerms(
    decimal Entitlement,
    AccrualFrequency Accrual,
    GrantTiming Timing,
    ResetFrequency Reset,
    decimal? Cap,
    int WaitingValue,
    WaitingPeriodUnit WaitingUnit,
    DateOnly ValidFrom,
    DateOnly? ValidUntil
)
{
    /// <summary>The terms of a paid policy; null for an unpaid one, which has no balance (LEAVE-03).</summary>
    public static PolicyTerms? Of(LeavePolicy policy) =>
        policy.Type == LeavePolicyType.Paid
            ? new PolicyTerms(
                policy.EntitlementDays!.Value,
                policy.AccrualFrequency!.Value,
                policy.GrantTiming!.Value,
                policy.ResetFrequency!.Value,
                policy.CarryForwardDays,
                policy.WaitingPeriodValue,
                policy.WaitingPeriodUnit,
                policy.ValidFrom,
                policy.ValidUntil
            )
            : null;
}

/// <summary>A person's employment: the joining date and the end date, if one is recorded.</summary>
public sealed record EmploymentWindow(DateOnly JoiningDate, DateOnly? EndDate)
{
    public bool Contains(DateOnly date) =>
        date >= JoiningDate && (EndDate is not { } end || date <= end);
}

/// <summary>The days of a policy's eligibility window (LEAVE-22); <see cref="End"/> null is open-ended.</summary>
public sealed record Eligibility(DateOnly Start, DateOnly? End)
{
    public bool Contains(DateOnly date) => date >= Start && (End is not { } end || date <= end);
}

/// <summary>A balance adjustment: the balance at the start of <see cref="EffectiveOn"/> (LEAVE-37).</summary>
public sealed record BalanceStatement(decimal Balance, DateOnly EffectiveOn);

/// <summary>
/// The live leave of one request on one date: the cost of its halves as read now (LEAVE-41) and
/// whether the request is Approved (otherwise Waiting).
/// </summary>
public sealed record LiveDay(Guid RequestId, DateOnly Date, decimal Cost, bool Approved);

public enum LeaveLedgerKind
{
    Reset,
    Grant,
    Adjustment,
    LeaveDay,
}

/// <summary>
/// One line of a balance's history (LEAVE-35): its change of the balance (negative for a reset's
/// dropped days and for leave) and the running balance after it.
/// </summary>
public sealed record LeaveLedgerEntry(
    DateOnly Date,
    LeaveLedgerKind Kind,
    decimal Amount,
    decimal Balance,
    Guid? RequestId = null
);

/// <summary>The figures of a paid balance for today's leave year (LEAVE-34).</summary>
public sealed record LeaveBalanceFigures(
    int Year,
    decimal CarriedForward,
    decimal Granted,
    decimal Adjusted,
    decimal Taken,
    decimal Balance,
    decimal Booked,
    decimal Waiting,
    decimal AvailableNow,
    decimal NextYearBooked,
    decimal NextYearWaiting
);

/// <summary>The first date the projected balance falls below zero, and by how much (LEAVE-61).</summary>
public sealed record Shortfall(DateOnly Date, decimal Days);

/// <summary>A date of a requested range that is not counted, and why (LEAVE-42).</summary>
public sealed record UncountedDate(DateOnly Date, WorkDayKind Kind, Guid? HolidayId);

/// <summary>The working days of a requested range with the halves asked for each (LEAVE-42).</summary>
public sealed record DayPlan(
    IReadOnlyList<(DateOnly Date, IReadOnlyList<DayHalf> Halves)> Days,
    IReadOnlyList<UncountedDate> Uncounted
)
{
    public decimal Total => Days.Sum(d => d.Halves.Count * LeaveRules.HalfDayCost);
}

public enum LeaveRounding
{
    /// <summary>Two decimals, halves away from zero (a monthly grant, LEAVE-23).</summary>
    Hundredths,

    /// <summary>The nearest half day, halves away from zero (a prorated grant, LEAVE-23).</summary>
    HalfDay,
}

/// <summary>
/// Every leave calculation (02-rules/leave.md): eligibility, grants with proration, the reset, the
/// balance replay and its figures, the projected-balance check and the counting of requested days.
/// Pure functions of plain values (05-architecture.md API-09).
/// </summary>
public static class LeaveRules
{
    public const decimal HalfDayCost = 0.5m;

    /// <summary>The longest range a request may cover, in calendar days (LEAVE-51).</summary>
    public const int MaxRangeDays = LeaveRequest.MaxRangeDays + 1;

    /// <summary>The one rounding of leave quantities (LEAVE-23): two decimals, or the nearest half day.</summary>
    public static decimal Round(decimal value, LeaveRounding rounding) =>
        rounding == LeaveRounding.HalfDay
            ? Math.Round(value * 2, MidpointRounding.AwayFromZero) / 2
            : Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>A typed quantity with more than two decimals is refused, never rounded (LEAVE-02).</summary>
    public static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;

    /// <summary>
    /// A date plus a waiting period; months and years keep the day of the month, clamped to the end
    /// of a shorter month (LEAVE-22).
    /// </summary>
    public static DateOnly AddPeriod(DateOnly date, int value, WaitingPeriodUnit unit) =>
        unit switch
        {
            WaitingPeriodUnit.Months => date.AddMonths(value),
            WaitingPeriodUnit.Years => date.AddYears(value),
            _ => date.AddDays(value),
        };

    /// <summary>
    /// LEAVE-22: from the later of joining plus the waiting period and the policy's valid-from, to
    /// the earlier of the end date and the valid-until. Null when the window is empty.
    /// </summary>
    public static Eligibility? EligibilityOf(PolicyTerms policy, EmploymentWindow employment)
    {
        var waited = AddPeriod(employment.JoiningDate, policy.WaitingValue, policy.WaitingUnit);
        var start = waited > policy.ValidFrom ? waited : policy.ValidFrom;
        DateOnly? end = (employment.EndDate, policy.ValidUntil) switch
        {
            ({ } a, { } b) => a < b ? a : b,
            ({ } a, null) => a,
            (null, { } b) => b,
            _ => null,
        };
        return end is { } last && last < start ? null : new Eligibility(start, end);
    }

    /// <summary>The full grant of a period (LEAVE-23): a December grant takes the monthly remainder.</summary>
    public static decimal FullGrant(PolicyTerms policy, int month)
    {
        if (policy.Accrual == AccrualFrequency.Yearly)
        {
            return policy.Entitlement;
        }

        var monthly = Round(policy.Entitlement / 12, LeaveRounding.Hundredths);
        return month == 12 ? policy.Entitlement - (11 * monthly) : monthly;
    }

    /// <summary>
    /// Every grant dated up to <paramref name="until"/> (LEAVE-21, LEAVE-23, LEAVE-24): one per
    /// period whose grant date falls in the eligibility window, prorated to the nearest half day
    /// when eligibility starts after the period's first day. Grants of no days are left out.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, decimal Amount)> Grants(
        PolicyTerms policy,
        Eligibility eligibility,
        DateOnly until
    )
    {
        var grants = new List<(DateOnly, decimal)>();
        var periodStart =
            policy.Accrual == AccrualFrequency.Yearly
                ? new DateOnly(eligibility.Start.Year, 1, 1)
                : new DateOnly(eligibility.Start.Year, eligibility.Start.Month, 1);
        while (periodStart <= until)
        {
            var periodEnd =
                policy.Accrual == AccrualFrequency.Yearly
                    ? new DateOnly(periodStart.Year, 12, 31)
                    : periodStart.AddMonths(1).AddDays(-1);
            var firstEligible = eligibility.Start > periodStart ? eligibility.Start : periodStart;
            var date = policy.Timing == GrantTiming.StartOfPeriod ? firstEligible : periodEnd;
            if (firstEligible <= periodEnd && eligibility.Contains(date) && date <= until)
            {
                var full = FullGrant(policy, periodStart.Month);
                var amount =
                    firstEligible == periodStart
                        ? full
                        : Round(
                            full
                                * (periodEnd.DayNumber - firstEligible.DayNumber + 1)
                                / (periodEnd.DayNumber - periodStart.DayNumber + 1),
                            LeaveRounding.HalfDay
                        );
                if (amount != 0)
                {
                    grants.Add((date, amount));
                }
            }

            periodStart = periodEnd.AddDays(1);
        }

        return grants;
    }

    /// <summary>
    /// LEAVE-33: replays the resets, grants, the adjustment and the leave days up to the end of
    /// <paramref name="until"/>, in date order and, on one date, in the order of LEAVE-32. Leave
    /// days of Waiting requests count only when <paramref name="withWaiting"/> (the projected
    /// balance of LEAVE-60); leave days outside the employment count nothing (LEAVE-24).
    /// </summary>
    public static IReadOnlyList<LeaveLedgerEntry> Ledger(
        PolicyTerms policy,
        EmploymentWindow employment,
        BalanceStatement? adjustment,
        IEnumerable<LiveDay> days,
        DateOnly until,
        bool withWaiting
    )
    {
        var events =
            new List<(DateOnly Date, LeaveLedgerKind Kind, decimal Value, Guid? Request)>();
        var eligibility = EligibilityOf(policy, employment);
        if (eligibility is not null)
        {
            if (policy.Reset == ResetFrequency.Yearly)
            {
                for (var year = eligibility.Start.Year + 1; year <= until.Year; year++)
                {
                    events.Add((new DateOnly(year, 1, 1), LeaveLedgerKind.Reset, 0, null));
                }
            }

            events.AddRange(
                Grants(policy, eligibility, until)
                    .Select(g => (g.Date, LeaveLedgerKind.Grant, g.Amount, (Guid?)null))
            );
        }

        if (adjustment is not null && adjustment.EffectiveOn <= until)
        {
            events.Add(
                (adjustment.EffectiveOn, LeaveLedgerKind.Adjustment, adjustment.Balance, null)
            );
        }

        events.AddRange(
            days.Where(d =>
                    (d.Approved || withWaiting)
                    && d.Date <= until
                    && d.Cost != 0
                    && employment.Contains(d.Date)
                )
                .Select(d => (d.Date, LeaveLedgerKind.LeaveDay, -d.Cost, (Guid?)d.RequestId))
        );

        var balance = 0m;
        var cap = policy.Cap ?? 0m;
        var entries = new List<LeaveLedgerEntry>(events.Count);
        foreach (var e in events.OrderBy(e => e.Date).ThenBy(e => e.Kind))
        {
            var change = e.Kind switch
            {
                LeaveLedgerKind.Reset => balance > cap ? cap - balance : 0,
                LeaveLedgerKind.Adjustment => e.Value - balance,
                _ => e.Value,
            };
            balance += change;
            entries.Add(new LeaveLedgerEntry(e.Date, e.Kind, change, balance, e.Request));
        }

        return entries;
    }

    /// <summary>The balance at the end of a date: the last entry dated on or before it, or zero.</summary>
    public static decimal BalanceAt(IReadOnlyList<LeaveLedgerEntry> ledger, DateOnly date) =>
        ledger.LastOrDefault(e => e.Date <= date)?.Balance ?? 0m;

    /// <summary>
    /// The lowest balance at the end of any date from <paramref name="from"/> to
    /// <paramref name="to"/>. A balance changes only on dates with entries, so those dates and
    /// <paramref name="from"/> itself are enough.
    /// </summary>
    public static decimal Lowest(
        IReadOnlyList<LeaveLedgerEntry> ledger,
        DateOnly from,
        DateOnly to
    ) => EndOfDayBalances(ledger, from, to).Min(b => b.Balance);

    /// <summary>
    /// LEAVE-61: the first date from <paramref name="from"/> to <paramref name="to"/> whose
    /// projected balance ends below zero, with the shortfall; null when there is none.
    /// </summary>
    public static Shortfall? FirstShortfall(
        IReadOnlyList<LeaveLedgerEntry> projected,
        DateOnly from,
        DateOnly to
    ) =>
        EndOfDayBalances(projected, from, to)
            .Where(b => b.Balance < 0)
            .Select(b => new Shortfall(b.Date, -b.Balance))
            .FirstOrDefault();

    /// <summary>
    /// LEAVE-34: the figures of today's leave year from the balance (Approved leave days only)
    /// and the projected balance (Approved and Waiting).
    /// </summary>
    public static LeaveBalanceFigures Figures(
        PolicyTerms policy,
        EmploymentWindow employment,
        BalanceStatement? adjustment,
        IReadOnlyList<LiveDay> days,
        DateOnly today
    )
    {
        var year = today.Year;
        var newYear = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);
        var counted = days.Where(d => employment.Contains(d.Date)).ToList();
        var actual = Ledger(policy, employment, adjustment, counted, today, withWaiting: false);
        var projected = Ledger(policy, employment, adjustment, counted, yearEnd, withWaiting: true);

        var carried = actual
            .LastOrDefault(e =>
                e.Date < newYear || (e.Date == newYear && e.Kind == LeaveLedgerKind.Reset)
            )
            ?.Balance
            ?? 0m;
        var thisYear = actual.Where(e => e.Date >= newYear).ToList();
        decimal Cost(Func<LiveDay, bool> which) => counted.Where(which).Sum(d => d.Cost);

        return new LeaveBalanceFigures(
            year,
            carried,
            thisYear.Where(e => e.Kind == LeaveLedgerKind.Grant).Sum(e => e.Amount),
            thisYear.Where(e => e.Kind == LeaveLedgerKind.Adjustment).Sum(e => e.Amount),
            Cost(d => d.Approved && d.Date >= newYear && d.Date <= today),
            BalanceAt(actual, today),
            Cost(d => d.Approved && d.Date > today && d.Date <= yearEnd),
            Cost(d => !d.Approved && d.Date >= newYear && d.Date <= yearEnd),
            Lowest(projected, today, yearEnd),
            Cost(d => d.Approved && d.Date.Year == year + 1),
            Cost(d => !d.Approved && d.Date.Year == year + 1)
        );
    }

    /// <summary>The cost of a live half (LEAVE-41): 0.5 on a working day as read now, else 0.</summary>
    public static decimal Cost(int halves, bool isWorkingDay) =>
        isWorkingDay ? halves * HalfDayCost : 0m;

    /// <summary>LEAVE-40: inside the employment, and a working day of the shift that is not a holiday.</summary>
    public static bool IsWorkingDay(WorkDayKind kind, DateOnly date, EmploymentWindow employment) =>
        kind == WorkDayKind.Working && employment.Contains(date);

    /// <summary>
    /// LEAVE-42: the halves to create for each working day of the range (both, or the one portion
    /// asked for that date), and the dates not counted with their reason.
    /// </summary>
    public static DayPlan Plan(
        IReadOnlyList<WorkDay> calendar,
        EmploymentWindow employment,
        IReadOnlyDictionary<DateOnly, DayHalf> portions
    )
    {
        var days = new List<(DateOnly, IReadOnlyList<DayHalf>)>();
        var uncounted = new List<UncountedDate>();
        foreach (var day in calendar.OrderBy(d => d.Date))
        {
            if (IsWorkingDay(day.Kind, day.Date, employment))
            {
                IReadOnlyList<DayHalf> halves = portions.TryGetValue(day.Date, out var half)
                    ? [half]
                    : [DayHalf.Morning, DayHalf.Afternoon];
                days.Add((day.Date, halves));
            }
            else
            {
                uncounted.Add(
                    new UncountedDate(
                        day.Date,
                        day.Kind == WorkDayKind.Holiday ? WorkDayKind.Holiday : WorkDayKind.Weekend,
                        day.HolidayId
                    )
                );
            }
        }

        return new DayPlan(days, uncounted);
    }

    /// <summary>LEAVE-51: from 1 January of today's leave year to 31 December of the next.</summary>
    public static bool WithinLeaveYears(DateOnly start, DateOnly end, DateOnly today) =>
        start >= new DateOnly(today.Year, 1, 1) && end <= new DateOnly(today.Year + 1, 12, 31);

    /// <summary>LEAVE-11: the person is in a policy's audience now.</summary>
    public static bool InScope(
        AudienceScope scope,
        IReadOnlyCollection<Guid> ids,
        Guid employeeId,
        Guid companyId,
        Guid? departmentId
    ) =>
        scope switch
        {
            AudienceScope.Everyone => true,
            AudienceScope.Company => ids.Contains(companyId),
            AudienceScope.Department => departmentId is { } d && ids.Contains(d),
            _ => ids.Contains(employeeId),
        };

    /// <summary>
    /// LEAVE-55: the dates where the request would leave the person holding both halves on a day
    /// that has punches. <paramref name="otherHalves"/> are the halves other live requests hold.
    /// </summary>
    public static IReadOnlyList<DateOnly> AttendanceClashes(
        IEnumerable<(DateOnly Date, IReadOnlyList<DayHalf> Halves)> requested,
        IReadOnlySet<DateOnly> punchedDates,
        IReadOnlySet<(DateOnly, DayHalf)> otherHalves
    ) =>
        [
            .. requested
                .Where(d => punchedDates.Contains(d.Date))
                .Where(d =>
                    d.Halves.Count == 2
                    || otherHalves.Contains(
                        (
                            d.Date,
                            d.Halves[0] == DayHalf.Morning ? DayHalf.Afternoon : DayHalf.Morning
                        )
                    )
                )
                .Select(d => d.Date)
                .Order(),
        ];

    // The balance at the end of `from` and of every later date up to `to` that has an entry.
    private static IEnumerable<(DateOnly Date, decimal Balance)> EndOfDayBalances(
        IReadOnlyList<LeaveLedgerEntry> ledger,
        DateOnly from,
        DateOnly to
    )
    {
        yield return (from, BalanceAt(ledger, from));
        foreach (var date in ledger.Select(e => e.Date).Where(d => d > from && d <= to).Distinct())
        {
            yield return (date, BalanceAt(ledger, date));
        }
    }
}

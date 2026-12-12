using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave;

/// <summary>The three policies and 40 requests in 09-demo.md §5.4, before attendance records.</summary>
public sealed class LeaveDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    public int Order => Demo.DemoSeedOrder.Leave;

    private static readonly TimeOnly SubmissionTime = new(9, 0);
    private static readonly TimeOnly DecisionTime = new(10, 0);

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var calendar = new DemoCalendar(context.Today);
        var saved = await db.Set<Employee>().ToListAsync(ct);
        var employees = saved
            .Concat(
                db.ChangeTracker.Entries<Employee>()
                    .Where(entry => entry.State == EntityState.Added)
                    .Select(entry => entry.Entity)
            )
            .Distinct()
            .ToDictionary(employee => employee.Id);
        var policies = AddPolicies(context);
        List<(LeaveRequest Request, IReadOnlyList<DateOnly> Days, DayHalf? Half)> claims = [];
        List<(LeaveRequest Request, DateOnly Submitted)> submissions = [];
        foreach (var demo in LeaveDemoStory.Named)
        {
            var owner = employees[context.Get($"employee:{demo.Employee}")];
            var start = LeaveDemoStory.On(calendar, demo.First);
            var end = LeaveDemoStory.On(calendar, demo.Last);
            var days = LeaveDemoStory.WorkingDays(calendar, start, end);
            var request = AddNamed(context, calendar, policies[demo.Policy], owner.Id, demo, days);
            claims.Add((request, days, demo.Half));
            submissions.Add((request, LeaveDemoStory.On(calendar, demo.Submitted)));
        }

        var further = AddFurther(context, calendar, policies[DemoPolicy.Annual], employees);
        claims.AddRange(further.Select(claim => (claim.Request, claim.Days, (DayHalf?)null)));
        submissions.AddRange(further.Select(claim => (claim.Request, claim.Submitted)));
        AddAdjustments(context, calendar, policies, employees, claims);
        await db.SaveChangesAsync(ct);

        // The insert stamps CreatedAt with now. Apply the story's timestamps once the rows exist.
        foreach (var (request, submitted) in submissions)
        {
            db.Entry(request).Property(row => row.CreatedAt).CurrentValue = new[]
            {
                clock.ToInstant(submitted, SubmissionTime),
                clock.Now,
                request.DecidedAt ?? clock.Now,
                request.CancelledAt ?? clock.Now,
            }.Min();
        }

        await db.SaveChangesAsync(ct);
    }

    private Dictionary<DemoPolicy, LeavePolicy> AddPolicies(DemoSeedContext context)
    {
        var annual = MakePolicy(
            "Annual leave",
            TagColor.Blue,
            20m,
            AccrualFrequency.Yearly,
            GrantTiming.StartOfPeriod,
            5m
        );
        var sick = MakePolicy(
            "Sick leave",
            TagColor.Emerald,
            12m,
            AccrualFrequency.Monthly,
            GrantTiming.EndOfPeriod
        );
        var unpaid = MakePolicy("Unpaid leave", TagColor.Violet);
        db.AddRange(annual, sick, unpaid);
        context.Register("leave-policy:annual", annual.Id);
        context.Register("leave-policy:sick", sick.Id);
        context.Register("leave-policy:unpaid", unpaid.Id);
        return new Dictionary<DemoPolicy, LeavePolicy>
        {
            [DemoPolicy.Annual] = annual,
            [DemoPolicy.Sick] = sick,
            [DemoPolicy.Unpaid] = unpaid,
        };
    }

    private static LeavePolicy MakePolicy(
        string name,
        TagColor color,
        decimal? entitlement = null,
        AccrualFrequency? accrual = null,
        GrantTiming? grant = null,
        decimal? cap = null
    ) =>
        LeavePolicy.Create(
            new LeavePolicySettings(
                name,
                "",
                color,
                entitlement.HasValue ? LeavePolicyType.Paid : LeavePolicyType.Unpaid,
                entitlement,
                accrual,
                grant,
                entitlement.HasValue ? ResetFrequency.Yearly : null,
                cap,
                0,
                WaitingPeriodUnit.Days,
                new DateOnly(2000, 1, 1),
                null,
                AudienceScope.Everyone,
                []
            )
        );

    private LeaveRequest AddNamed(
        DemoSeedContext context,
        DemoCalendar calendar,
        LeavePolicy policy,
        Guid employeeId,
        DemoLeave demo,
        IReadOnlyList<DateOnly> dates
    )
    {
        var request = new LeaveRequest(employeeId, policy.Id, dates[0], dates[^1], demo.Reason);
        var days = AddDays(request, dates, demo.Half);
        if (demo is { Decided: { } offset, Decider: { } number })
        {
            var at = clock.ToInstant(LeaveDemoStory.On(calendar, offset), DecisionTime);
            if (at > clock.Now)
            {
                at = clock.Now;
            }

            var decider = context.Get($"employee:{number}");
            switch (demo.Status)
            {
                case LeaveRequestStatus.Approved:
                    request.Approve(decider, at, null);
                    break;
                case LeaveRequestStatus.Rejected:
                    request.Reject(decider, at, demo.Note, days);
                    break;
                case LeaveRequestStatus.Cancelled:
                    request.Cancel(decider, at, demo.Note, calendar.Today, dates[0], days);
                    break;
            }
        }

        context.Register($"leave-request:l{demo.Number}", request.Id);
        return request;
    }

    private List<(
        LeaveRequest Request,
        IReadOnlyList<DateOnly> Days,
        DateOnly Submitted
    )> AddFurther(
        DemoSeedContext context,
        DemoCalendar calendar,
        LeavePolicy policy,
        Dictionary<Guid, Employee> employees
    )
    {
        List<(LeaveRequest Request, IReadOnlyList<DateOnly> Days, DateOnly Submitted)> claims = [];
        foreach (var number in LeaveDemoStory.FurtherPeople)
        {
            var owner = employees[context.Get($"employee:{number}")];
            var first =
                number % 2 != 0
                    ? calendar.Before(10 + ((7 * number) % 40))
                    : calendar.After(5 + ((5 * number) % 30));
            if (first < owner.JoiningDate)
            {
                first = calendar.OnOrAfter(owner.JoiningDate);
            }

            var dates = FurtherDates(calendar, number, first);
            var request = new LeaveRequest(owner.Id, policy.Id, dates[0], dates[^1], "");
            AddDays(request, dates, null);
            var approver = owner.ReportingManagerId ?? context.Get("employee:1");
            var submitted = FurtherSubmission(calendar, dates[0], number);
            var decided = calendar.OnOrAfter(submitted.AddDays(1));
            var decidedAt = clock.ToInstant(decided, DecisionTime);
            request.Approve(approver, decidedAt <= clock.Now ? decidedAt : clock.Now, null);
            claims.Add((request, dates, submitted));
        }

        return claims;
    }

    private static DateOnly FurtherSubmission(DemoCalendar calendar, DateOnly first, int number)
    {
        if (first > calendar.Today)
        {
            return calendar.Before(1 + number % 10);
        }

        for (var i = 0; i < 6; i++)
        {
            first = calendar.OnOrBefore(first.AddDays(-1));
        }

        return first;
    }

    private static List<DateOnly> FurtherDates(DemoCalendar calendar, int number, DateOnly first)
    {
        List<DateOnly> dates = [];
        var length = 1 + number % 3;
        DateOnly? collision = LeaveDemoStory.AttendanceExceptions.TryGetValue(
            number,
            out var offset
        )
            ? LeaveDemoStory.On(calendar, offset)
            : null;
        var holidays = DemoCalendar
            .Holidays.Select(holiday => DemoCalendar.HolidayDate(calendar.Today, holiday.Offset))
            .ToHashSet();
        for (var date = first; dates.Count < length; date = date.AddDays(1))
        {
            if (date == collision || holidays.Contains(date))
            {
                dates.Clear();
            }
            else if (calendar.IsWorkingDay(date))
            {
                dates.Add(date);
            }
        }

        return dates;
    }

    private List<LeaveRequestDay> AddDays(
        LeaveRequest request,
        IReadOnlyList<DateOnly> dates,
        DayHalf? half
    )
    {
        IReadOnlyList<DayHalf> halves = half is { } portion
            ? [portion]
            : [DayHalf.Morning, DayHalf.Afternoon];
        var days = dates
            .SelectMany(date =>
                halves.Select(portion => new LeaveRequestDay(request, date, portion))
            )
            .ToList();
        db.Add(request);
        db.AddRange(days);
        return days;
    }

    private (Guid Diego, Guid Linh) AddManualAdjustments(
        DemoSeedContext context,
        DemoCalendar calendar,
        LeavePolicy annual
    )
    {
        var year = new DateOnly(calendar.Today.Year, 1, 1);
        var diego = context.Get("employee:16");
        var linh = context.Get("employee:51");
        var effective = calendar.Before(20);
        db.Add(
            new LeaveBalanceAdjustment(
                diego,
                annual.Id,
                12m,
                effective > year ? effective : year,
                "On-call weekends, agreed with Mateo"
            )
        );
        db.Add(
            new LeaveBalanceAdjustment(
                linh,
                annual.Id,
                6m,
                year,
                "Correction of last year's carry-forward"
            )
        );
        return (diego, linh);
    }

    private void AddAdjustments(
        DemoSeedContext context,
        DemoCalendar calendar,
        Dictionary<DemoPolicy, LeavePolicy> policies,
        Dictionary<Guid, Employee> employees,
        List<(LeaveRequest Request, IReadOnlyList<DateOnly> Days, DayHalf? Half)> claims
    )
    {
        var annual = policies[DemoPolicy.Annual];
        var (diego, linh) = AddManualAdjustments(context, calendar, annual);
        var byPolicy = policies.Values.ToDictionary(policy => policy.Id);
        foreach (
            var group in claims
                .Where(claim =>
                    claim.Request.Status
                        is LeaveRequestStatus.Waiting
                            or LeaveRequestStatus.Approved
                )
                .Where(claim =>
                    claim.Request.LeavePolicyId != annual.Id
                    || (claim.Request.EmployeeId != diego && claim.Request.EmployeeId != linh)
                )
                .GroupBy(claim => (claim.Request.EmployeeId, claim.Request.LeavePolicyId))
        )
        {
            var owner = employees[group.Key.EmployeeId];
            var terms = PolicyTerms.Of(byPolicy[group.Key.LeavePolicyId]);
            if (terms is null)
            {
                continue;
            }

            var events = group
                .SelectMany(claim =>
                    claim.Days.Select(date => new LiveDay(
                        claim.Request.Id,
                        date,
                        claim.Half.HasValue ? 0.5m : 1m,
                        claim.Request.Status == LeaveRequestStatus.Approved
                    ))
                )
                .ToList();
            var employment = new EmploymentWindow(owner.JoiningDate, owner.EndDate);
            AddOpeningAdjustment(owner.Id, group.Key.LeavePolicyId, terms, employment, events);
        }
    }

    private void AddOpeningAdjustment(
        Guid ownerId,
        Guid policyId,
        PolicyTerms terms,
        EmploymentWindow employment,
        List<LiveDay> events
    )
    {
        var until = events.Max(day => day.Date);
        var ledger = LeaveRules.Ledger(terms, employment, null, events, until, withWaiting: true);
        if (LeaveRules.FirstShortfall(ledger, events.Min(day => day.Date), until) is { } shortfall)
        {
            var opening = new DateOnly(shortfall.Date.Year, 1, 1);
            db.Add(
                new LeaveBalanceAdjustment(
                    ownerId,
                    policyId,
                    events.Sum(day => day.Cost),
                    opening,
                    "Opening balance agreed at hire"
                )
            );
        }
    }
}

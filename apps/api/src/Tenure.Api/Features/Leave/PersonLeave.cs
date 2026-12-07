using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave;

/// <summary>A person as the leave rules see them: employment, company and department (LEAVE-11).</summary>
public sealed record LeavePerson(
    Guid Id,
    string Name,
    Guid CompanyId,
    Guid? DepartmentId,
    EmploymentWindow Employment
);

/// <summary>One live half of a person's leave, with its request's policy and status.</summary>
public sealed record LiveHalf(
    Guid RequestId,
    Guid PolicyId,
    DateOnly Date,
    DayHalf Half,
    bool Approved
);

/// <summary>
/// Everything about one person's leave that a balance or a request check needs, read with a fixed
/// number of queries (LEAVE-33): the person, their live halves, their adjustments and the work
/// calendar over the dates involved, from which each live half's cost is read now (LEAVE-41).
/// </summary>
public sealed class PersonLeave
{
    private readonly Dictionary<DateOnly, WorkDay> _calendar;

    private PersonLeave(
        LeavePerson person,
        IReadOnlyList<LiveHalf> halves,
        IReadOnlyDictionary<Guid, LeaveBalanceAdjustment> adjustments,
        Dictionary<DateOnly, WorkDay> calendar
    )
    {
        Person = person;
        Halves = halves;
        Adjustments = adjustments;
        _calendar = calendar;
    }

    public LeavePerson Person { get; }

    public IReadOnlyList<LiveHalf> Halves { get; }

    /// <summary>The person's adjustment by policy (at most one each, LEAVE-38).</summary>
    public IReadOnlyDictionary<Guid, LeaveBalanceAdjustment> Adjustments { get; }

    /// <summary>
    /// Loads a person. <paramref name="from"/> and <paramref name="to"/> widen the calendar to a
    /// requested range, so one load serves a preview or a submission too.
    /// </summary>
    public static async Task<PersonLeave> LoadAsync(
        AppDbContext db,
        IWorkCalendar calendar,
        Guid employeeId,
        CancellationToken ct,
        DateOnly? from = null,
        DateOnly? to = null
    )
    {
        var person = await PersonAsync(db, employeeId, ct);
        var halves = await (
            from day in db.Set<LeaveRequestDay>()
            join request in db.Set<LeaveRequest>() on day.LeaveRequestId equals request.Id
            where day.EmployeeId == employeeId && day.IsActive
            select new LiveHalf(
                request.Id,
                request.LeavePolicyId,
                day.Date,
                day.Half,
                request.Status == LeaveRequestStatus.Approved
            )
        )
            .AsNoTracking()
            .ToListAsync(ct);
        var adjustments = await db.Set<LeaveBalanceAdjustment>()
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId)
            .ToDictionaryAsync(a => a.LeavePolicyId, ct);

        var dates = halves.Select(h => h.Date).ToList();
        if (from is { } f && to is { } t)
        {
            dates.Add(f);
            dates.Add(t);
        }

        var days =
            dates.Count == 0
                ? []
                : await calendar.GetDaysAsync(employeeId, dates.Min(), dates.Max(), ct);
        return new PersonLeave(person, halves, adjustments, days.ToDictionary(d => d.Date));
    }

    public static async Task<LeavePerson> PersonAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    ) =>
        await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.Id == employeeId)
            .Select(e => new LeavePerson(
                e.Id,
                e.Name,
                e.CompanyId,
                e.DepartmentId,
                new EmploymentWindow(e.JoiningDate, e.EndDate)
            ))
            .SingleAsync(ct);

    /// <summary>The work calendar's answer for a date this load covers.</summary>
    public WorkDay Day(DateOnly date) => _calendar[date];

    /// <summary>The dates from <paramref name="from"/> to <paramref name="to"/>, as the calendar reads them.</summary>
    public IReadOnlyList<WorkDay> Range(DateOnly from, DateOnly to) =>
        [.. _calendar.Values.Where(d => d.Date >= from && d.Date <= to).OrderBy(d => d.Date)];

    /// <summary>LEAVE-40 on a date this load covers.</summary>
    public bool IsWorkingDay(DateOnly date) =>
        _calendar.TryGetValue(date, out var day)
        && LeaveRules.IsWorkingDay(day.Kind, date, Person.Employment);

    /// <summary>The live leave of a policy per request and date, with its cost now (LEAVE-41).</summary>
    public IReadOnlyList<LiveDay> LiveDays(Guid policyId) =>
        ToDays(Halves.Where(h => h.PolicyId == policyId));

    /// <summary>The cost of a set of halves per request and date (LEAVE-41).</summary>
    public IReadOnlyList<LiveDay> ToDays(IEnumerable<LiveHalf> halves) =>
        [
            .. halves
                .GroupBy(h => (h.RequestId, h.Date))
                .Select(g => new LiveDay(
                    g.Key.RequestId,
                    g.Key.Date,
                    LeaveRules.Cost(g.Count(), IsWorkingDay(g.Key.Date)),
                    g.First().Approved
                )),
        ];

    /// <summary>The person's adjustment of a policy as the rules read it.</summary>
    public BalanceStatement? Statement(Guid policyId) =>
        Adjustments.TryGetValue(policyId, out var a)
            ? new BalanceStatement(a.BalanceDays, a.EffectiveOn)
            : null;
}

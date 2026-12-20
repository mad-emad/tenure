using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.Requests;

/// <summary>The common preview and submission rules, with the approval-time checks (LEAVE-44, LEAVE-63).</summary>
public sealed class LeaveRequestChecks(AppDbContext db, IWorkCalendar calendar)
{
    internal sealed record Prepared(
        LeavePolicy Policy,
        DayPlan Plan,
        decimal? LowestProjectedBalance
    );

    internal async Task<Prepared> PrepareAsync(
        LeaveRequestInput input,
        Guid employeeId,
        DateOnly today,
        CancellationToken ct
    )
    {
        input.CheckRange(today);
        var start = input.StartDate!.Value;
        var end = input.EndDate!.Value;
        var policy = await db.RequireReferenceAsync<LeavePolicy>(
            input.LeavePolicyId!.Value,
            "leavePolicyId",
            ct
        );
        var person = await PersonLeave.LoadAsync(db, calendar, employeeId, ct, start, end);
        CheckEligibility(policy, person.Person, start, end);
        var plan = LeaveRules.Plan(
            person.Range(start, end),
            person.Person.Employment,
            input.CheckPortions(person)
        );
        if (plan.Days.Count == 0)
        {
            throw new DomainException(LeaveErrors.NoWorkingDays);
        }

        var other = person.Halves.Select(day => (day.Date, day.Half)).ToHashSet();
        CheckOverlap(plan, other);
        await CheckAttendanceAsync(
            employeeId,
            plan.Days,
            other,
            LeaveErrors.DaysHaveAttendance,
            ct
        );
        var additions = plan.Days.Select(day => new LiveDay(
            Guid.Empty,
            day.Date,
            LeaveRules.Cost(day.Halves.Count, isWorkingDay: true),
            Approved: false
        ));
        var projected = CheckBalance(
            policy,
            person,
            additions,
            today,
            plan.Days[0].Date,
            LeaveErrors.InsufficientBalance
        );
        return new Prepared(policy, plan, projected);
    }

    internal async Task CheckApprovalAsync(
        LeaveRequest request,
        DateOnly today,
        CancellationToken ct
    )
    {
        var policy = await db.RequireAsync<LeavePolicy>(request.LeavePolicyId, ct);
        var person = await PersonLeave.LoadAsync(
            db,
            calendar,
            request.EmployeeId,
            ct,
            request.StartDate,
            request.EndDate
        );
        var own = person.Halves.Where(day => day.RequestId == request.Id).ToList();
        if (own.Exists(day => !person.Person.Employment.Contains(day.Date)))
        {
            throw new DomainException(LeaveErrors.OutsideEmploymentAtApproval);
        }

        var other = person
            .Halves.Where(day => day.RequestId != request.Id)
            .Select(day => (day.Date, day.Half))
            .ToHashSet();
        IReadOnlyList<(DateOnly Date, IReadOnlyList<DayHalf> Halves)> days =
        [
            .. own.GroupBy(day => day.Date)
                .Select(group =>
                    (group.Key, (IReadOnlyList<DayHalf>)[.. group.Select(day => day.Half)])
                ),
        ];
        await CheckAttendanceAsync(
            request.EmployeeId,
            days,
            other,
            LeaveErrors.DaysHaveAttendanceAtApproval,
            ct
        );
        CheckBalance(
            policy,
            person,
            [],
            today,
            own.Min(day => day.Date),
            LeaveErrors.InsufficientBalanceAtApproval
        );
    }

    private static void CheckEligibility(
        LeavePolicy policy,
        LeavePerson person,
        DateOnly start,
        DateOnly end
    )
    {
        if (!person.Employment.Contains(start) || !person.Employment.Contains(end))
        {
            throw new DomainException(LeaveErrors.OutsideEmployment);
        }

        if (start < policy.ValidFrom || end > policy.ValidUntil)
        {
            throw new DomainException(LeaveErrors.OutsidePolicyValidity);
        }

        if (
            !LeaveRules.InScope(
                policy.AudienceScope,
                policy.AudienceIds,
                person.Id,
                person.CompanyId,
                person.DepartmentId
            )
        )
        {
            throw new DomainException(LeaveErrors.NotInPolicy);
        }
    }

    private static void CheckOverlap(DayPlan plan, HashSet<(DateOnly, DayHalf)> other)
    {
        var overlaps = plan
            .Days.Where(day => day.Halves.Any(half => other.Contains((day.Date, half))))
            .Select(day => day.Date)
            .ToList();
        if (overlaps.Count > 0)
        {
            throw DateProblem(LeaveErrors.LeaveOverlap, overlaps);
        }
    }

    private async Task CheckAttendanceAsync(
        Guid employeeId,
        IReadOnlyList<(DateOnly Date, IReadOnlyList<DayHalf> Halves)> days,
        IReadOnlySet<(DateOnly, DayHalf)> other,
        ErrorCode error,
        CancellationToken ct
    )
    {
        var dates = days.Select(day => day.Date).ToList();
        var punched = await db.Set<AttendanceDay>()
            .Where(day =>
                day.EmployeeId == employeeId
                && dates.Contains(day.Date)
                && db.Set<AttendancePunch>().Any(punch => punch.AttendanceDayId == day.Id)
            )
            .Select(day => day.Date)
            .ToListAsync(ct);
        var clashes = LeaveRules.AttendanceClashes(days, punched.ToHashSet(), other);
        if (clashes.Count > 0)
        {
            throw DateProblem(error, clashes);
        }
    }

    private static decimal? CheckBalance(
        LeavePolicy policy,
        PersonLeave person,
        IEnumerable<LiveDay> additions,
        DateOnly today,
        DateOnly first,
        ErrorCode error
    )
    {
        if (PolicyTerms.Of(policy) is not { } terms)
        {
            return null;
        }

        var days = person.LiveDays(policy.Id).Concat(additions).ToList();
        var from = today < first ? today : first;
        var until = days.Max(day => day.Date);
        var ledger = LeaveRules.Ledger(
            terms,
            person.Person.Employment,
            person.Statement(policy.Id),
            days,
            until,
            withWaiting: true
        );
        if (LeaveRules.FirstShortfall(ledger, from, until) is { } shortfall)
        {
            throw new DomainException(
                error,
                FormattableString.Invariant(
                    $"Short by {shortfall.Days:0.##} {(shortfall.Days == 1 ? "day" : "days")} on {shortfall.Date:yyyy-MM-dd}."
                )
            );
        }

        return LeaveRules.Lowest(ledger, from, until);
    }

    private static DomainException DateProblem(ErrorCode error, IEnumerable<DateOnly> dates) =>
        new(
            error,
            $"{error.Title} {string.Join(", ", dates.Select(date => FormattableString.Invariant($"{date:yyyy-MM-dd}")))}."
        );
}

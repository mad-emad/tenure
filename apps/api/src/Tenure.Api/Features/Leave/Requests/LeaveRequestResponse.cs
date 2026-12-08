using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Balances;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Requests;

public sealed record LeaveRequestResponse(
    Guid Id,
    LeaveEmployee Employee,
    LeavePolicyRef Policy,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason,
    LeaveRequestStatus Status,
    decimal Total,
    IReadOnlyList<PreviewLeaveRequest.CountedDay> Days,
    DateTimeOffset CreatedAt,
    LeaveEmployee? DecidedBy,
    DateTimeOffset? DecidedAt,
    string DecisionNote,
    LeaveEmployee? CancelledBy,
    DateTimeOffset? CancelledAt,
    DateOnly? EmploymentEndsOn,
    IReadOnlyList<LeaveEmployee> WaitingFor,
    LeaveBalanceFigures? Balance,
    decimal? LowestProjectedBalance,
    IReadOnlyList<LeaveCalendar.Entry> OtherReportsAway,
    LeaveRequestResponse.Actions Can
)
{
    public sealed record Actions(
        bool Approve,
        bool Reject,
        bool Cancel,
        bool CancellationNeedsNote
    );

    public static async Task<LeaveRequestResponse> ReadAsync(
        LeaveRequest request,
        AppDbContext db,
        IWorkCalendar calendar,
        Access access,
        DateOnly today,
        CancellationToken ct
    )
    {
        var policy = await db.RequireAsync<LeavePolicy>(request.LeavePolicyId, ct);
        var context = await PersonLeave.LoadAsync(
            db,
            calendar,
            request.EmployeeId,
            ct,
            request.StartDate,
            request.EndDate
        );
        var days = await ReadDaysAsync(db, context, request.Id, ct);
        var mayDecide = await access.CanDecideAsync(DecisionKind.Leave, request.EmployeeId, ct);
        var waiting = request.Status == LeaveRequestStatus.Waiting;
        var actions = AllowedActions(request, days, today, access, mayDecide, waiting);
        var people = await DecisionPeopleAsync(db, access, request, waiting, ct);
        var (balance, projected) = ComputeBalance(context, policy, today, days);
        var away = await OtherReportsAsync(
            db,
            calendar,
            access,
            request,
            today,
            days,
            mayDecide,
            ct
        );

        return new LeaveRequestResponse(
            request.Id,
            new LeaveEmployee(context.Person.Id, context.Person.Name),
            new LeavePolicyRef(policy.Id, policy.Name, policy.Color, policy.Type),
            request.StartDate,
            request.EndDate,
            request.Reason,
            request.Status,
            days.Sum(day => day.Cost),
            days,
            request.CreatedAt,
            people.DecidedBy,
            request.DecidedAt,
            request.DecisionNote,
            people.CancelledBy,
            request.CancelledAt,
            RequestNotes.EmploymentEndsOn(
                access,
                request.EmployeeId,
                waiting,
                context.Person.Employment.EndDate
            ),
            people.WaitingFor,
            balance,
            projected,
            away,
            actions
        );
    }

    private static Actions AllowedActions(
        LeaveRequest request,
        List<PreviewLeaveRequest.CountedDay> days,
        DateOnly today,
        Access access,
        bool mayDecide,
        bool waiting
    )
    {
        var cancelApproved =
            request.Status == LeaveRequestStatus.Approved && days.Count > 0 && days[0].Date > today;
        return new Actions(
            waiting && mayDecide,
            waiting && mayDecide,
            (waiting && access.IsSelf(request.EmployeeId)) || (cancelApproved && mayDecide),
            cancelApproved && mayDecide
        );
    }

    private static async Task<IReadOnlyList<LeaveCalendar.Entry>> OtherReportsAsync(
        AppDbContext db,
        IWorkCalendar calendar,
        Access access,
        LeaveRequest request,
        DateOnly today,
        List<PreviewLeaveRequest.CountedDay> days,
        bool mayDecide,
        CancellationToken ct
    ) =>
        mayDecide
            ? await LeaveCalendar.OtherReportsAsync(
                db,
                calendar,
                access,
                request,
                days.Select(day => day.Date).ToHashSet(),
                today,
                ct
            )
            : [];

    private static async Task<List<PreviewLeaveRequest.CountedDay>> ReadDaysAsync(
        AppDbContext db,
        PersonLeave context,
        Guid requestId,
        CancellationToken ct
    )
    {
        var rows = await db.Set<LeaveRequestDay>()
            .AsNoTracking()
            .Where(day => day.LeaveRequestId == requestId)
            .OrderBy(day => day.Date)
            .ThenBy(day => day.Half)
            .ToListAsync(ct);
        return rows.GroupBy(day => day.Date)
            .Select(group => new PreviewLeaveRequest.CountedDay(
                group.Key,
                [.. group.Select(day => day.Half)],
                LeaveRules.Cost(group.Count(), context.IsWorkingDay(group.Key))
            ))
            .ToList();
    }

    private static async Task<(
        LeaveEmployee? DecidedBy,
        LeaveEmployee? CancelledBy,
        IReadOnlyList<LeaveEmployee> WaitingFor
    )> DecisionPeopleAsync(
        AppDbContext db,
        Access access,
        LeaveRequest request,
        bool waiting,
        CancellationToken ct
    )
    {
        var deciders = waiting
            ? await access.EligibleDecidersAsync(DecisionKind.Leave, request.EmployeeId, ct)
            : [];
        var ids = new[] { request.DecidedBy, request.CancelledBy }
            .OfType<Guid>()
            .Concat(deciders)
            .Distinct()
            .ToList();
        var people =
            ids.Count == 0
                ? new Dictionary<Guid, LeaveEmployee>()
                : await db.Set<Employee>()
                    .AsNoTracking()
                    .Where(person => ids.Contains(person.Id))
                    .Select(person => new LeaveEmployee(person.Id, person.Name))
                    .ToDictionaryAsync(person => person.Id, ct);
        return (
            request.DecidedBy is { } by ? people.GetValueOrDefault(by) : null,
            request.CancelledBy is { } cancelled ? people.GetValueOrDefault(cancelled) : null,
            [
                .. deciders
                    .Where(people.ContainsKey)
                    .Select(id => people[id])
                    .OrderBy(person => person.Name, StringComparer.OrdinalIgnoreCase),
            ]
        );
    }

    private static (LeaveBalanceFigures? Balance, decimal? Lowest) ComputeBalance(
        PersonLeave context,
        LeavePolicy policy,
        DateOnly today,
        List<PreviewLeaveRequest.CountedDay> requestDays
    )
    {
        if (PolicyTerms.Of(policy) is not { } terms)
        {
            return (null, null);
        }

        var days = context.LiveDays(policy.Id);
        var statement = context.Statement(policy.Id);
        var from =
            requestDays.Count > 0 && requestDays[0].Date < today ? requestDays[0].Date : today;
        var end = days.Select(day => day.Date).Append(today).Max();
        var ledger = LeaveRules.Ledger(
            terms,
            context.Person.Employment,
            statement,
            days,
            end,
            withWaiting: true
        );
        return (
            LeaveRules.Figures(terms, context.Person.Employment, statement, days, today),
            LeaveRules.Lowest(ledger, from, end)
        );
    }
}

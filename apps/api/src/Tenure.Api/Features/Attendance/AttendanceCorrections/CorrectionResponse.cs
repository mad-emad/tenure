using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.AttendanceDays;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary>A proposed time as an instant and as the local date and time it was filed with.</summary>
public sealed record ProposedTime(DateTimeOffset At, DateOnly Date, TimeOnly Time)
{
    public static ProposedTime From(DateTimeOffset at, OrgClock clock)
    {
        var local = clock.ToLocal(at);
        return new(at, DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local));
    }
}

/// <summary>A person named on a correction.</summary>
public sealed record PersonName(Guid Id, string Name);

/// <summary>
/// One attendance correction with the day's current punches beside the proposed ones, who may
/// decide it while it waits, and the actions the caller may take (02-rules/attendance.md ATT-53,
/// ATT-57; 05-architecture.md API-25).
/// </summary>
public sealed record CorrectionResponse(
    Guid Id,
    PersonName Employee,
    DateOnly Date,
    string Reason,
    ProposedTime ProposedCheckIn,
    ProposedTime ProposedCheckOut,
    AttendanceCorrectionStatus Status,
    PersonName? DecidedBy,
    DateTimeOffset? DecidedAt,
    string DecisionNote,
    DateTimeOffset CreatedAt,
    IReadOnlyList<PunchResponse> CurrentPunches,
    IReadOnlyList<PersonName> WaitingFor,
    DateOnly? EmploymentEndsOn,
    CorrectionResponse.Actions Can
)
{
    public sealed record Actions(bool Approve, bool Reject, bool Withdraw);

    public static async Task<CorrectionResponse> LoadAsync(
        AppDbContext db,
        Access access,
        OrgClock clock,
        AttendanceCorrection c,
        CancellationToken ct
    )
    {
        var waiting = c.Status == AttendanceCorrectionStatus.Waiting;
        var deciders = waiting
            ? await access.EligibleDecidersAsync(CorrectionApproval.Kind, c.EmployeeId, ct)
            : [];
        var nameIds = deciders.Append(c.EmployeeId).ToList();
        if (c.DecidedBy is { } decider)
        {
            nameIds.Add(decider);
        }

        var people = await db.Set<Employee>()
            .Where(e => nameIds.Contains(e.Id))
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.EndDate,
            })
            .ToDictionaryAsync(e => e.Id, ct);
        string Name(Guid id) => people.TryGetValue(id, out var person) ? person.Name : "";

        var punches = await (
            from p in db.Set<AttendancePunch>()
            join d in db.Set<AttendanceDay>() on p.AttendanceDayId equals d.Id
            where d.EmployeeId == c.EmployeeId && d.Date == c.Date
            orderby p.OccurredAt
            select new LoadedPunch(p.Id, d.Id, d.EmployeeId, d.Date, p.Kind, p.OccurredAt, p.Source)
        )
            .AsNoTracking()
            .ToListAsync(ct);

        var mayDecide =
            waiting && await access.CanDecideAsync(CorrectionApproval.Kind, c.EmployeeId, ct);
        return new CorrectionResponse(
            c.Id,
            new PersonName(c.EmployeeId, Name(c.EmployeeId)),
            c.Date,
            c.Reason,
            ProposedTime.From(c.ProposedCheckIn, clock),
            ProposedTime.From(c.ProposedCheckOut, clock),
            c.Status,
            c.DecidedBy is { } by ? new PersonName(by, Name(by)) : null,
            c.DecidedAt,
            c.DecisionNote,
            c.CreatedAt,
            [.. punches.Select(p => PunchResponse.From(p, clock))],
            [
                .. deciders
                    .Select(id => new PersonName(id, Name(id)))
                    .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase),
            ],
            RequestNotes.EmploymentEndsOn(
                access,
                c.EmployeeId,
                waiting,
                people.TryGetValue(c.EmployeeId, out var requester) ? requester.EndDate : null
            ),
            new Actions(mayDecide, mayDecide, waiting && access.IsSelf(c.EmployeeId))
        );
    }
}

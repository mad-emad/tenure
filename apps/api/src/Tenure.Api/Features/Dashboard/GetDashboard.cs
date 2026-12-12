using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Dashboard;

/// <summary>
/// <c>GET /api/v1/dashboard</c>: the Admin dashboard's figures, computed in one request in the
/// organization's time zone (02-rules/dashboard-and-activity.md DASH-10 to DASH-15). The sign-in
/// activity card reads <c>GET /api/v1/sign-in-activity</c> (DASH-16). No figure carries pay.
/// </summary>
public static class GetDashboard
{
    /// <summary>A company's or department's head count; a null id is "no department".</summary>
    public sealed record GroupCount(Guid? Id, string Name, int Count);

    /// <summary>DASH-10: the buckets add up to <see cref="Total"/>; the groups break it down (09-demo.md).</summary>
    public sealed record HeadCount(
        int Total,
        int Registered,
        int YetToRegister,
        int NotInvited,
        IReadOnlyList<GroupCount> ByCompany,
        IReadOnlyList<GroupCount> ByDepartment
    );

    /// <summary>DASH-11: organization-wide counts of the decisions waiting for an Admin.</summary>
    public sealed record WaitingDecisions(
        int LeaveRequests,
        int AttendanceCorrections,
        int ExpenseRequests,
        int ExpensesToPay,
        int Loans,
        int Documents,
        int Exits
    );

    public sealed record DatedPerson(PersonCard Person, DateOnly Date);

    public sealed record LeavingPerson(
        PersonCard Person,
        DateOnly Date,
        EmploymentEndReason? EndReason
    );

    public sealed record Anniversary(PersonCard Person, DateOnly Date, int Years);

    public sealed record Response(
        DateOnly Today,
        HeadCount HeadCount,
        WaitingDecisions Waiting,
        IReadOnlyList<DatedPerson> NewHires,
        IReadOnlyList<LeavingPerson> Leaving,
        IReadOnlyList<DatedPerson> Birthdays,
        IReadOnlyList<Anniversary> Anniversaries
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetDashboard))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var window = DashboardRules.DashboardWindowDays;
        var people = await LoadPeopleAsync(db, today, clock.Now, ct);
        var current = people.Where(p => p.EndDate is null || p.EndDate >= today).ToList();

        var newHires = current
            .Where(p => DashboardRules.IsWithinWindow(p.JoiningDate, today, window))
            .Select(p => new Dated(p.Id, p.JoiningDate))
            .ToList();
        var leaving = people
            .Where(p => p.EndDate is { } end && DashboardRules.IsWithinWindow(end, today, window))
            .Select(p => new Dated(p.Id, p.EndDate!.Value, Reason: p.EndReason))
            .ToList();
        var (birthdays, anniversaries) = Celebrations(current, today);

        var cards = await DashboardPeople.CardsAsync(
            db,
            [
                .. newHires
                    .Concat(leaving)
                    .Concat(birthdays)
                    .Concat(anniversaries)
                    .Select(x => x.Id)
                    .Distinct(),
            ],
            ct
        );

        return TypedResults.Ok(
            new Response(
                today,
                await HeadCountAsync(db, current, ct),
                await WaitingAsync(db, ct),
                [.. Sorted(newHires, cards).Select(x => new DatedPerson(cards[x.Id], x.Date))],
                [
                    .. Sorted(leaving, cards)
                        .Select(x => new LeavingPerson(cards[x.Id], x.Date, x.Reason)),
                ],
                [.. Sorted(birthdays, cards).Select(x => new DatedPerson(cards[x.Id], x.Date))],
                [
                    .. Sorted(anniversaries, cards)
                        .Select(x => new Anniversary(cards[x.Id], x.Date, x.Years)),
                ]
            )
        );
    }

    private static (List<Dated> Birthdays, List<Dated> Anniversaries) Celebrations(
        List<Row> current,
        DateOnly today
    )
    {
        var dates = DashboardRules.CelebrationDates(today);
        var birthdays = current
            .Select(p =>
                p.DateOfBirth is { } birth && DashboardRules.MatchingDate(birth, dates) is { } on
                    ? new Dated(p.Id, on)
                    : null
            )
            .OfType<Dated>()
            .ToList();
        var anniversaries = current
            .Select(p =>
                DashboardRules.MatchingDate(p.JoiningDate, dates) is { } on
                && DashboardRules.AnniversaryYears(p.JoiningDate, on) is { } years
                    ? new Dated(p.Id, on, years)
                    : null
            )
            .OfType<Dated>()
            .ToList();
        return (birthdays, anniversaries);
    }

    private sealed record Dated(
        Guid Id,
        DateOnly Date,
        int Years = 0,
        EmploymentEndReason? Reason = null
    );

    private static IEnumerable<Dated> Sorted(
        IEnumerable<Dated> rows,
        Dictionary<Guid, PersonCard> cards
    ) => rows.OrderBy(x => x.Date).ThenBy(x => cards[x.Id].Name, StringComparer.OrdinalIgnoreCase);

    // Everyone not ended, plus those who left inside the window, for the Leaving card (DASH-13).
    private static Task<List<Row>> LoadPeopleAsync(
        AppDbContext db,
        DateOnly today,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var from = today.AddDays(-DashboardRules.DashboardWindowDays);
        return db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.EndDate == null || e.EndDate >= from)
            .Select(e => new Row(
                e.Id,
                e.CompanyId,
                e.DepartmentId,
                e.JoiningDate,
                e.EndDate,
                e.EndReason,
                e.DateOfBirth,
                db.Set<Account>().Any(a => a.Id == e.Id && a.ActivatedAt != null),
                db.Set<AccountToken>()
                    .Any(t =>
                        t.AccountId == e.Id
                        && t.Purpose == TokenPurpose.Invitation
                        && t.UsedAt == null
                        && t.RevokedAt == null
                        && t.ExpiresAt > now
                    )
            ))
            .ToListAsync(ct);
    }

    private sealed record Row(
        Guid Id,
        Guid CompanyId,
        Guid? DepartmentId,
        DateOnly JoiningDate,
        DateOnly? EndDate,
        EmploymentEndReason? EndReason,
        DateOnly? DateOfBirth,
        bool Activated,
        bool HasOpenInvitation
    );

    private static async Task<HeadCount> HeadCountAsync(
        AppDbContext db,
        List<Row> current,
        CancellationToken ct
    )
    {
        var buckets = current
            .GroupBy(p => DashboardRules.RegistrationOf(p.Activated, p.HasOpenInvitation))
            .ToDictionary(g => g.Key, g => g.Count());
        var companies = await db.Set<Company>()
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var departments = await db.Set<Department>()
            .AsNoTracking()
            .ToDictionaryAsync(d => d.Id, d => d.Name, ct);

        return new HeadCount(
            current.Count,
            buckets.GetValueOrDefault(Registration.Registered),
            buckets.GetValueOrDefault(Registration.YetToRegister),
            buckets.GetValueOrDefault(Registration.NotInvited),
            [
                .. current
                    .GroupBy(p => p.CompanyId)
                    .Select(g => new GroupCount(
                        g.Key,
                        companies.GetValueOrDefault(g.Key, ""),
                        g.Count()
                    ))
                    .OrderByDescending(g => g.Count)
                    .ThenBy(g => g.Name, StringComparer.OrdinalIgnoreCase),
            ],
            [
                .. current
                    .GroupBy(p => p.DepartmentId)
                    .Select(g => new GroupCount(
                        g.Key,
                        g.Key is { } id ? departments.GetValueOrDefault(id, "") : "",
                        g.Count()
                    ))
                    .OrderByDescending(g => g.Count)
                    .ThenBy(g => g.Name, StringComparer.OrdinalIgnoreCase),
            ]
        );
    }

    private static async Task<WaitingDecisions> WaitingAsync(
        AppDbContext db,
        CancellationToken ct
    ) =>
        new(
            await db.Set<LeaveRequest>()
                .CountAsync(r => r.Status == LeaveRequestStatus.Waiting, ct),
            await db.Set<AttendanceCorrection>()
                .CountAsync(c => c.Status == AttendanceCorrectionStatus.Waiting, ct),
            await db.Set<ExpenseRequest>()
                .CountAsync(r => r.Status == ExpenseRequestStatus.Waiting, ct),
            await db.Set<ExpenseRequest>()
                .CountAsync(r => r.Status == ExpenseRequestStatus.Approved, ct),
            await db.Set<Loan>().CountAsync(l => l.Status == LoanStatus.Waiting, ct),
            await db.Set<EmployeeDocument>()
                .CountAsync(d => d.Status == EmployeeDocumentStatus.Waiting, ct),
            await db.Set<ExitRequest>().CountAsync(r => r.Status == ExitRequestStatus.Waiting, ct)
        );
}

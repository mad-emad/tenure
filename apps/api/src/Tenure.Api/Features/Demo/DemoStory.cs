using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Demo;

/// <summary>Which of the three demo people (09-demo.md §3), by a fixed key, never by a user id (SEC-39).</summary>
public enum DemoPersonKey
{
    HrAdmin,
    TeamLead,
    Contributor,
}

/// <summary>One card of the "ready" screen (09-demo.md §2.4, DEMO-10, DEMO-15).</summary>
public sealed record DemoPersonCard(
    DemoPersonKey Person,
    string Name,
    string JobTitle,
    AccountKind AccountKind,
    string Summary,
    string? PictureUrl
);

/// <summary>The counts of the "ready" screen, read from the rows (DEMO-10).</summary>
public sealed record DemoCounts(
    int People,
    int Departments,
    int WaitingForDecision,
    int AttendanceDays
);

/// <summary>The body of a demo start or start-over (DEMO-10).</summary>
public sealed record DemoStartResponse(
    DateTimeOffset ExpiresAt,
    IReadOnlyList<DemoPersonCard> People,
    DemoCounts Counts
);

/// <summary>
/// What the demo pages say about the story, read from the demo organization's own rows: the
/// three people of the organization row (DEMO-20) and the counts of DEMO-10. Only the sentence
/// of each card is fixed text, written here once so the web app never holds it (DEMO-15).
/// </summary>
public static class DemoStory
{
    public const string OrganizationName = "Northstar Labs";
    public const string Currency = "USD";

    private static readonly (DemoPersonKey Key, string Summary)[] Summaries =
    [
        (
            DemoPersonKey.HrAdmin,
            "Sees the whole company: every approval waiting, everyone's pay, people, policies and settings. Mateo's conference expense is waiting for her."
        ),
        (
            DemoPersonKey.TeamLead,
            "Runs the Platform team. Amara's leave request and attendance correction are waiting for him."
        ),
        (
            DemoPersonKey.Contributor,
            "Checks in, requests leave, files expenses and sees her own pay. Her leave request is waiting for Mateo."
        ),
    ];

    /// <summary>The user id of a demo person, always from the organization row (DEMO-20).</summary>
    public static Guid IdOf(OrganizationRow organization, DemoPersonKey person) =>
        (
            person switch
            {
                DemoPersonKey.HrAdmin => organization.DemoAdminId,
                DemoPersonKey.TeamLead => organization.DemoTeamLeadId,
                DemoPersonKey.Contributor => organization.DemoContributorId,
                _ => null,
            }
        ) ?? throw new InvalidOperationException("A demo organization names its three people.");

    /// <summary>Which demo person a user is, or null for anyone else in the roster.</summary>
    public static DemoPersonKey? KeyOf(OrganizationRow organization, Guid userId) =>
        Enum.GetValues<DemoPersonKey>()
            .Select(k => (DemoPersonKey?)k)
            .FirstOrDefault(k => IdOf(organization, k!.Value) == userId);

    /// <summary>The three cards, in the order HR Admin, team lead, contributor; the db is entered.</summary>
    public static async Task<IReadOnlyList<DemoPersonCard>> PeopleAsync(
        AppDbContext db,
        OrganizationRow organization,
        CancellationToken ct
    )
    {
        var ids = Summaries.Select(s => IdOf(organization, s.Key)).ToList();
        var rows = await (
            from employee in db.Set<Employee>()
            join account in db.Set<Account>() on employee.Id equals account.Id
            where ids.Contains(employee.Id)
            select new
            {
                employee.Id,
                employee.Name,
                employee.JobTitle,
                account.Kind,
                PictureFileId = db.Set<StoredFile>()
                    .Where(f =>
                        f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == employee.Id
                    )
                    .Select(f => (Guid?)f.Id)
                    .FirstOrDefault(),
            }
        )
            .AsNoTracking()
            .ToDictionaryAsync(r => r.Id, ct);

        return
        [
            .. Summaries.Select(s =>
            {
                var row = rows[IdOf(organization, s.Key)];
                return new DemoPersonCard(
                    s.Key,
                    row.Name,
                    row.JobTitle,
                    row.Kind,
                    s.Summary,
                    row.PictureFileId is { } file ? $"/api/v1/files/{file}" : null
                );
            }),
        ];
    }

    /// <summary>
    /// The counts of the "ready" screen; waiting for a decision counts leave requests, attendance
    /// corrections, expense claims, loans, documents to verify and resignations (§2.4).
    /// </summary>
    public static async Task<DemoCounts> CountsAsync(AppDbContext db, CancellationToken ct)
    {
        var people = await db.Set<Employee>().CountAsync(ct);
        var departments = await db.Set<Department>().CountAsync(ct);
        var waiting =
            await db.Set<LeaveRequest>().CountAsync(r => r.Status == LeaveRequestStatus.Waiting, ct)
            + await db.Set<AttendanceCorrection>()
                .CountAsync(r => r.Status == AttendanceCorrectionStatus.Waiting, ct)
            + await db.Set<ExpenseRequest>()
                .CountAsync(r => r.Status == ExpenseRequestStatus.Waiting, ct)
            + await db.Set<Loan>().CountAsync(r => r.Status == LoanStatus.Waiting, ct)
            + await db.Set<EmployeeDocument>()
                .CountAsync(r => r.Status == EmployeeDocumentStatus.Waiting, ct)
            + await db.Set<ExitRequest>()
                .CountAsync(
                    r => r.Kind == ExitKind.Resignation && r.Status == ExitRequestStatus.Waiting,
                    ct
                );
        var attendanceDays = await db.Set<AttendanceDay>().CountAsync(ct);
        return new DemoCounts(people, departments, waiting, attendanceDays);
    }
}

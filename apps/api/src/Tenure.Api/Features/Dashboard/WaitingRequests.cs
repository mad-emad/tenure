using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Dashboard;

/// <summary>The kinds of request the home and My team list (DASH-22, DASH-32).</summary>
public enum RequestKind
{
    LeaveRequest,
    AttendanceCorrection,
    ExpenseRequest,
    Loan,
    Resignation,
    EmployeeDocument,
}

/// <summary>
/// One waiting request as a card line: what it is, when it was filed, and the facts that tell it
/// apart. <see cref="Title"/> is the leave policy, the correction's reason, the expense title, the
/// loan type or the document type; empty for a resignation. A correction's date is both
/// <see cref="StartDate"/> and <see cref="EndDate"/>; a resignation's last working day is
/// <see cref="EndDate"/>. <see cref="Amount"/> is an expense claim's total or a loan's amount.
/// </summary>
public sealed record RequestSummary(
    RequestKind Kind,
    Guid Id,
    DateTimeOffset SubmittedAt,
    string Title,
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? Amount
);

/// <summary>A waiting request with the person who filed it.</summary>
internal sealed record WaitingRow(Guid EmployeeId, RequestSummary Request);

/// <summary>
/// Reads the requests in <c>Waiting</c> of a set of people from each module's entities. The
/// manager's set is the three kinds a manager decides (04-security.md AUTHZ-11); a person's own
/// set adds loans, a resignation and documents (DASH-22).
/// </summary>
internal static class WaitingRequests
{
    public static readonly RequestKind[] ManagerKinds =
    [
        RequestKind.LeaveRequest,
        RequestKind.AttendanceCorrection,
        RequestKind.ExpenseRequest,
    ];

    public static readonly RequestKind[] AllKinds = Enum.GetValues<RequestKind>();

    public static async Task<List<WaitingRow>> LoadAsync(
        AppDbContext db,
        IReadOnlyCollection<Guid> people,
        IReadOnlyCollection<RequestKind> kinds,
        CancellationToken ct
    )
    {
        List<WaitingRow> rows = [];
        if (people.Count == 0)
        {
            return rows;
        }

        foreach (var kind in kinds)
        {
            rows.AddRange(await LoadKindAsync(db, people, kind, ct));
        }

        return rows;
    }

    private static Task<List<WaitingRow>> LoadKindAsync(
        AppDbContext db,
        IReadOnlyCollection<Guid> people,
        RequestKind kind,
        CancellationToken ct
    ) =>
        (
            kind switch
            {
                RequestKind.LeaveRequest => Leave(db, people),
                RequestKind.AttendanceCorrection => Corrections(db, people),
                RequestKind.ExpenseRequest => Expenses(db, people),
                RequestKind.Loan => Loans(db, people),
                RequestKind.Resignation => Resignations(db, people),
                RequestKind.EmployeeDocument => Documents(db, people),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
            }
        ).ToListAsync(ct);

    private static IQueryable<WaitingRow> Leave(
        AppDbContext db,
        IReadOnlyCollection<Guid> people
    ) =>
        from request in db.Set<LeaveRequest>().AsNoTracking()
        join policy in db.Set<LeavePolicy>() on request.LeavePolicyId equals policy.Id
        where people.Contains(request.EmployeeId) && request.Status == LeaveRequestStatus.Waiting
        select new WaitingRow(
            request.EmployeeId,
            new RequestSummary(
                RequestKind.LeaveRequest,
                request.Id,
                request.CreatedAt,
                policy.Name,
                request.StartDate,
                request.EndDate,
                null
            )
        );

    private static IQueryable<WaitingRow> Corrections(
        AppDbContext db,
        IReadOnlyCollection<Guid> people
    ) =>
        db.Set<AttendanceCorrection>()
            .AsNoTracking()
            .Where(c =>
                people.Contains(c.EmployeeId) && c.Status == AttendanceCorrectionStatus.Waiting
            )
            .Select(c => new WaitingRow(
                c.EmployeeId,
                new RequestSummary(
                    RequestKind.AttendanceCorrection,
                    c.Id,
                    c.CreatedAt,
                    c.Reason,
                    c.Date,
                    c.Date,
                    null
                )
            ));

    private static IQueryable<WaitingRow> Expenses(
        AppDbContext db,
        IReadOnlyCollection<Guid> people
    ) =>
        db.Set<ExpenseRequest>()
            .AsNoTracking()
            .Where(r => people.Contains(r.EmployeeId) && r.Status == ExpenseRequestStatus.Waiting)
            .Select(r => new WaitingRow(
                r.EmployeeId,
                new RequestSummary(
                    RequestKind.ExpenseRequest,
                    r.Id,
                    r.CreatedAt,
                    r.Title,
                    null,
                    null,
                    db.Set<ExpenseItem>().Where(i => i.ExpenseRequestId == r.Id).Sum(i => i.Amount)
                )
            ));

    private static IQueryable<WaitingRow> Loans(
        AppDbContext db,
        IReadOnlyCollection<Guid> people
    ) =>
        from loan in db.Set<Loan>().AsNoTracking()
        join type in db.Set<LoanType>() on loan.LoanTypeId equals type.Id
        where people.Contains(loan.EmployeeId) && loan.Status == LoanStatus.Waiting
        select new WaitingRow(
            loan.EmployeeId,
            new RequestSummary(
                RequestKind.Loan,
                loan.Id,
                loan.CreatedAt,
                type.Name,
                null,
                null,
                loan.Amount
            )
        );

    // Only a resignation: a termination about a person is never theirs to follow while it waits
    // (02-rules/exits.md EXIT-30).
    private static IQueryable<WaitingRow> Resignations(
        AppDbContext db,
        IReadOnlyCollection<Guid> people
    ) =>
        db.Set<ExitRequest>()
            .AsNoTracking()
            .Where(r =>
                people.Contains(r.EmployeeId)
                && r.Kind == ExitKind.Resignation
                && r.Status == ExitRequestStatus.Waiting
            )
            .Select(r => new WaitingRow(
                r.EmployeeId,
                new RequestSummary(
                    RequestKind.Resignation,
                    r.Id,
                    r.CreatedAt,
                    "",
                    null,
                    r.LastWorkingDate,
                    null
                )
            ));

    private static IQueryable<WaitingRow> Documents(
        AppDbContext db,
        IReadOnlyCollection<Guid> people
    ) =>
        from document in db.Set<EmployeeDocument>().AsNoTracking()
        join type in db.Set<DocumentType>() on document.DocumentTypeId equals type.Id
        where
            people.Contains(document.EmployeeId)
            && document.Status == EmployeeDocumentStatus.Waiting
        select new WaitingRow(
            document.EmployeeId,
            new RequestSummary(
                RequestKind.EmployeeDocument,
                document.Id,
                document.CreatedAt,
                type.Name,
                null,
                null,
                null
            )
        );
}

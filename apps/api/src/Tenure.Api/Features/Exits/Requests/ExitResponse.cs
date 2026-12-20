using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Exits.Requests;

/// <summary>The employee leaving, with company and department context.</summary>
public sealed record ExitEmployeeRef(
    Guid Id,
    string Name,
    string EmployeeNumber,
    string JobTitle,
    string CompanyName,
    string? DepartmentName,
    DateOnly? EndDate
);

/// <summary>A named employee reference (filer or decider).</summary>
public sealed record ExitNamedRef(Guid Id, string Name);

/// <summary>One attachment on an exit request (X-60, X-62).</summary>
public sealed record ExitAttachmentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Url
);

/// <summary>An asset currently assigned to the leaving person (EXIT-24, EXIT-27).</summary>
public sealed record ExitHeldAsset(
    Guid Id,
    string Tag,
    string Name,
    string AssetTypeName,
    AssetCondition Condition
);

/// <summary>A Waiting or post-last-day Approved leave request for information (EXIT-24).</summary>
public sealed record ExitLeaveItem(
    Guid Id,
    string PolicyName,
    DateOnly StartDate,
    DateOnly EndDate,
    LeaveRequestStatus Status
);

/// <summary>A Waiting attendance correction for information (EXIT-24).</summary>
public sealed record ExitCorrectionItem(Guid Id, DateOnly Date, string Reason);

/// <summary>A Waiting expense request for information (EXIT-24).</summary>
public sealed record ExitExpenseItem(Guid Id, string Title, decimal TotalAmount);

/// <summary>An open loan for information, omitting monetary amount (EXIT-24, AUTHZ-31).</summary>
public sealed record ExitLoanItem(Guid Id, string LoanTypeName, LoanStatus Status);

/// <summary>A direct report who will need a new manager (EXIT-24, EXIT-26).</summary>
public sealed record ExitDirectReport(Guid Id, string Name, string EmployeeNumber, string JobTitle);

/// <summary>Assets and open items shown to Admins for recovery and follow-up (EXIT-24).</summary>
public sealed record ExitOpenItems(
    IReadOnlyList<ExitHeldAsset> HeldAssets,
    IReadOnlyList<ExitLeaveItem> WaitingLeave,
    IReadOnlyList<ExitLeaveItem> ApprovedLeaveAfterLastDay,
    IReadOnlyList<ExitCorrectionItem> WaitingCorrections,
    IReadOnlyList<ExitExpenseItem> WaitingExpenses,
    IReadOnlyList<ExitLoanItem> OpenLoans,
    IReadOnlyList<ExitDirectReport> DirectReports
);

/// <summary>Actions the caller may take on an exit request (API-25).</summary>
public sealed record ExitAccess(
    bool Edit,
    bool Withdraw,
    bool Approve,
    bool Reject,
    bool ManageAttachments
);

/// <summary>Full detail of an exit request (EXIT-01 to EXIT-33).</summary>
public sealed record ExitDetailResponse(
    Guid Id,
    ExitEmployeeRef Employee,
    ExitNamedRef FiledBy,
    ExitKind Kind,
    DateOnly LastWorkingDate,
    string Reason,
    bool DiscussedWithEmployee,
    ExitRequestStatus Status,
    ExitTab Tab,
    ExitNamedRef? DecidedBy,
    DateTimeOffset? DecidedAt,
    bool ApprovedAutomatically,
    string DecisionNote,
    DateOnly? EmploymentEndsOn,
    bool LastDayPassed,
    bool TargetIsDemoProtected,
    IReadOnlyList<ExitAttachmentResponse> Attachments,
    ExitOpenItems? OpenItems,
    ExitAccess Can,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
)
{
    public static string FileUrl(Guid fileId) => $"/api/v1/files/{fileId}";

    public static async Task<ExitDetailResponse?> LoadAsync(
        AppDbContext db,
        Access access,
        Guid id,
        DateOnly today,
        CancellationToken ct
    )
    {
        var exit = await db.Set<ExitRequest>()
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.Id == id, ct);
        return exit is null ? null : await BuildAsync(db, access, exit, today, ct);
    }

    public static async Task<ExitDetailResponse> BuildAsync(
        AppDbContext db,
        Access access,
        ExitRequest exit,
        DateOnly today,
        CancellationToken ct
    )
    {
        var employee = await LoadEmployeeRefAsync(db, exit.EmployeeId, ct);
        var actors = await LoadActorsAsync(db, exit, ct);
        var attachments = await LoadAttachmentsAsync(db, exit.Id, ct);
        var openItems = access.IsAdmin
            ? await LoadOpenItemsAsync(db, exit.EmployeeId, exit.LastWorkingDate, today, ct)
            : null;
        var targetProtected =
            access.IsAdmin && await ExitApproval.IsDemoPersonAsync(db, exit.EmployeeId, ct);
        var can = await ComputeAccessAsync(
            access,
            exit,
            targetProtected
                || employee.EndDate is not null
                || !ExitsRules.CanApproveOnDate(exit.LastWorkingDate, today),
            ct
        );

        return new ExitDetailResponse(
            exit.Id,
            employee,
            new ExitNamedRef(exit.FiledById, actors.GetValueOrDefault(exit.FiledById, "")),
            exit.Kind,
            exit.LastWorkingDate,
            exit.Reason,
            exit.DiscussedWithEmployee,
            exit.Status,
            ExitsRules.TabOf(exit.Status, exit.LastWorkingDate, today),
            exit.DecidedBy is { } deciderId && actors.TryGetValue(deciderId, out var name)
                ? new ExitNamedRef(deciderId, name)
                : null,
            exit.DecidedAt,
            exit.WasApprovedAutomatically,
            exit.DecisionNote,
            RequestNotes.EmploymentEndsOn(
                access,
                exit.EmployeeId,
                exit.Status == ExitRequestStatus.Waiting,
                employee.EndDate
            ),
            exit.Status == ExitRequestStatus.Waiting && exit.LastWorkingDate < today,
            targetProtected,
            attachments,
            openItems,
            can,
            exit.CreatedAt,
            exit.UpdatedAt
        );
    }

    // `approvalBlocked`: a protected demo person (DEMO-22), a person who already has an end date
    // (ExitApproval.EnsureNoEndDate), or a last working day that has passed (EXIT-11); rejecting
    // stays possible.
    private static async Task<ExitAccess> ComputeAccessAsync(
        Access access,
        ExitRequest exit,
        bool approvalBlocked,
        CancellationToken ct
    )
    {
        var isWaiting = exit.Status == ExitRequestStatus.Waiting;
        var isFiler = access.IsSelf(exit.FiledById);
        var canDecide =
            isWaiting
            && await access.CanDecideAsync(DecisionKind.Exit, exit.EmployeeId, ct, exit.FiledById);
        return new ExitAccess(
            Edit: isFiler && isWaiting,
            Withdraw: isFiler && isWaiting,
            Approve: canDecide && !approvalBlocked,
            Reject: canDecide,
            ManageAttachments: isFiler && isWaiting
        );
    }

    private static Task<ExitEmployeeRef> LoadEmployeeRefAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    ) =>
        (
            from employee in db.Set<Employee>().AsNoTracking()
            join company in db.Set<Company>().AsNoTracking() on employee.CompanyId equals company.Id
            join department in db.Set<Department>().AsNoTracking()
                on employee.DepartmentId equals department.Id
                into departments
            from department in departments.DefaultIfEmpty()
            where employee.Id == employeeId
            select new ExitEmployeeRef(
                employee.Id,
                employee.Name,
                employee.EmployeeNumber,
                employee.JobTitle,
                company.Name,
                department != null ? department.Name : null,
                employee.EndDate
            )
        ).SingleAsync(ct);

    private static Task<Dictionary<Guid, string>> LoadActorsAsync(
        AppDbContext db,
        ExitRequest exit,
        CancellationToken ct
    )
    {
        Guid[] ids =
        [
            .. new Guid?[] { exit.FiledById, exit.DecidedBy }
                .OfType<Guid>()
                .Distinct(),
        ];
        return db.Set<Employee>()
            .AsNoTracking()
            .Where(e => ids.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => e.Name, ct);
    }

    private static Task<List<ExitAttachmentResponse>> LoadAttachmentsAsync(
        AppDbContext db,
        Guid exitId,
        CancellationToken ct
    ) =>
        db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.ExitRequestAttachment && f.OwnerId == exitId)
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.Id)
            .Select(f => new ExitAttachmentResponse(
                f.Id,
                f.FileName,
                f.ContentType,
                f.SizeBytes,
                FileUrl(f.Id)
            ))
            .ToListAsync(ct);

    private static async Task<ExitOpenItems> LoadOpenItemsAsync(
        AppDbContext db,
        Guid employeeId,
        DateOnly lastWorkingDate,
        DateOnly today,
        CancellationToken ct
    )
    {
        var assets = await LoadHeldAssetsAsync(db, employeeId, ct);
        var (waitingLeave, approvedAfter) = await LoadLeaveItemsAsync(
            db,
            employeeId,
            lastWorkingDate,
            ct
        );
        var corrections = await db.Set<AttendanceCorrection>()
            .AsNoTracking()
            .Where(c =>
                c.EmployeeId == employeeId && c.Status == AttendanceCorrectionStatus.Waiting
            )
            .OrderBy(c => c.Date)
            .Select(c => new ExitCorrectionItem(c.Id, c.Date, c.Reason))
            .ToListAsync(ct);
        var expenses = await LoadWaitingExpensesAsync(db, employeeId, ct);
        var loans = await LoadOpenLoansAsync(db, employeeId, ct);
        var reports = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e =>
                e.ReportingManagerId == employeeId && (e.EndDate == null || e.EndDate >= today)
            )
            .OrderBy(e => e.Name)
            .Select(e => new ExitDirectReport(e.Id, e.Name, e.EmployeeNumber, e.JobTitle))
            .ToListAsync(ct);

        return new ExitOpenItems(
            assets,
            waitingLeave,
            approvedAfter,
            corrections,
            expenses,
            loans,
            reports
        );
    }

    private static Task<List<ExitHeldAsset>> LoadHeldAssetsAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    ) =>
        (
            from asset in db.Set<Asset>().AsNoTracking()
            join type in db.Set<AssetType>().AsNoTracking() on asset.AssetTypeId equals type.Id
            where asset.HolderId == employeeId && asset.Status == AssetStatus.Assigned
            orderby asset.Tag
            select new ExitHeldAsset(asset.Id, asset.Tag, asset.Name, type.Name, asset.Condition)
        ).ToListAsync(ct);

    private static async Task<(List<ExitLeaveItem>, List<ExitLeaveItem>)> LoadLeaveItemsAsync(
        AppDbContext db,
        Guid employeeId,
        DateOnly lastWorkingDate,
        CancellationToken ct
    )
    {
        var rows = await (
            from leave in db.Set<LeaveRequest>().AsNoTracking()
            join policy in db.Set<LeavePolicy>().AsNoTracking()
                on leave.LeavePolicyId equals policy.Id
            where
                leave.EmployeeId == employeeId
                && (
                    leave.Status == LeaveRequestStatus.Waiting
                    || (
                        leave.Status == LeaveRequestStatus.Approved
                        && leave.EndDate > lastWorkingDate
                    )
                )
            orderby leave.StartDate
            select new ExitLeaveItem(
                leave.Id,
                policy.Name,
                leave.StartDate,
                leave.EndDate,
                leave.Status
            )
        ).ToListAsync(ct);

        return (
            rows.Where(r => r.Status == LeaveRequestStatus.Waiting).ToList(),
            rows.Where(r => r.Status == LeaveRequestStatus.Approved).ToList()
        );
    }

    private static Task<List<ExitExpenseItem>> LoadWaitingExpensesAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    ) =>
        db.Set<ExpenseRequest>()
            .AsNoTracking()
            .Where(e => e.EmployeeId == employeeId && e.Status == ExpenseRequestStatus.Waiting)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new ExitExpenseItem(
                e.Id,
                e.Title,
                db.Set<ExpenseItem>()
                    .Where(i => i.ExpenseRequestId == e.Id)
                    .Sum(i => (decimal?)i.Amount)
                    ?? 0m
            ))
            .ToListAsync(ct);

    private static Task<List<ExitLoanItem>> LoadOpenLoansAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    ) =>
        (
            from loan in db.Set<Loan>().AsNoTracking()
            join type in db.Set<LoanType>().AsNoTracking() on loan.LoanTypeId equals type.Id
            where
                loan.EmployeeId == employeeId
                && (loan.Status == LoanStatus.Approved || loan.Status == LoanStatus.PaidOut)
            orderby loan.CreatedAt descending
            select new ExitLoanItem(loan.Id, type.Name, loan.Status)
        ).ToListAsync(ct);
}

using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Activity;

/// <summary>
/// The Activity module's part of the demo story (09-demo.md SEED-61, SEED-62): earlier sign-in
/// events for the three demo people, the organization-created event, #46 Grace's withdrawn
/// resignation trail, and audit events for every seeded decision across the organization.
/// </summary>
public sealed class ActivityDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>Runs last among demo seeds so every seeded decision record is present (API-41).</summary>
    public int Order => 1300;

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var run = new Run(db, clock, context);
        await run.LoadPeopleAsync(ct);
        run.SeedSignIns();
        await run.SeedBaselineEventsAsync(ct);
        await run.SeedLeaveAndAttendanceAsync(ct);
        await run.SeedLoansAsync(ct);
        await run.SeedExpensesAsync(ct);
        await run.SeedDocumentsAndAssetsAsync(ct);
        await run.SeedHiringAsync(ct);
        await run.SeedExitsAsync(ct);
        await db.SaveChangesAsync(ct);
    }

    private sealed class Run(AppDbContext db, OrgClock clock, DemoSeedContext context)
    {
        private readonly DemoCalendar _calendar = new(context.Today);
        private readonly DateTimeOffset _now = clock.Now;
        private Dictionary<Guid, string> _names = [];

        public async Task LoadPeopleAsync(CancellationToken ct) =>
            _names = await db.Set<Employee>()
                .AsNoTracking()
                .ToDictionaryAsync(e => e.Id, e => e.Name, ct);

        public void SeedSignIns()
        {
            // SEED-61: three earlier sign-in events for each of the three demo people.
            (int DaysAgo, TimeOnly Time)[] slots =
            [
                (1, new(8, 55)),
                (3, new(9, 2)),
                (6, new(8, 47)),
            ];
            Guid[] demoAccounts = [context.HrAdminId, context.TeamLeadId, context.ContributorId];
            foreach (var accountId in demoAccounts)
            {
                foreach (var (daysAgo, time) in slots)
                {
                    var instant = Clamp(clock.ToInstant(_calendar.Before(daysAgo), time));
                    db.Add(new SignInEvent(accountId, instant));
                }
            }
        }

        public async Task SeedBaselineEventsAsync(CancellationToken ct)
        {
            var org = await db.Set<OrganizationRow>()
                .AsNoTracking()
                .SingleAsync(o => o.Id == context.OrganizationId, ct);

            // SEED-62: "Demo organization created" at P by System.
            db.Add(
                new AuditEvent(
                    _now,
                    null,
                    AuditEvent.SystemActorName,
                    ActivityLog.ActionCode("Organization", ActivityAction.Created),
                    "Organization",
                    org.Id,
                    org.Name,
                    null,
                    "Demo organization created"
                )
            );

            // SEED-62: #46 Grace's withdrawn resignation (deleted record; only its two audit events remain).
            var graceId = context.Get("employee:46");
            var graceName = NameOf(graceId);
            var withdrawnExitId = Guid.CreateVersion7();
            Add(
                At(30, 10, 0),
                graceId,
                nameof(ExitRequest),
                ActivityAction.Created,
                withdrawnExitId,
                graceName,
                "Personal reasons"
            );
            Add(
                At(25, 14, 30),
                graceId,
                nameof(ExitRequest),
                ActivityAction.Withdrawn,
                withdrawnExitId,
                graceName
            );
        }

        public async Task SeedLeaveAndAttendanceAsync(CancellationToken ct)
        {
            var leaves = await db.Set<LeaveRequest>()
                .AsNoTracking()
                .Where(l => l.Status != LeaveRequestStatus.Waiting)
                .ToListAsync(ct);
            foreach (var l in leaves)
            {
                var label = $"{NameOf(l.EmployeeId)} ({Iso(l.StartDate)}–{Iso(l.EndDate)})";
                if (l.DecidedAt is { } decidedAt)
                {
                    var action =
                        l.Status == LeaveRequestStatus.Rejected
                            ? ActivityAction.Rejected
                            : ActivityAction.Approved;
                    Add(
                        decidedAt,
                        l.DecidedBy,
                        nameof(LeaveRequest),
                        action,
                        l.Id,
                        label,
                        l.DecisionNote
                    );
                }

                if (l.Status == LeaveRequestStatus.Cancelled && l.CancelledAt is { } cancelledAt)
                {
                    Add(
                        cancelledAt,
                        l.CancelledBy,
                        nameof(LeaveRequest),
                        ActivityAction.Cancelled,
                        l.Id,
                        label
                    );
                }
            }

            var corrections = await db.Set<AttendanceCorrection>()
                .AsNoTracking()
                .Where(c => c.Status != AttendanceCorrectionStatus.Waiting && c.DecidedAt != null)
                .ToListAsync(ct);
            foreach (var c in corrections)
            {
                var action =
                    c.Status == AttendanceCorrectionStatus.Approved
                        ? ActivityAction.Approved
                        : ActivityAction.Rejected;
                Add(
                    c.DecidedAt!.Value,
                    c.DecidedBy,
                    nameof(AttendanceCorrection),
                    action,
                    c.Id,
                    $"{NameOf(c.EmployeeId)} ({Iso(c.Date)})",
                    c.DecisionNote
                );
            }
        }

        public async Task SeedLoansAsync(CancellationToken ct)
        {
            var loans = await db.Set<Loan>()
                .AsNoTracking()
                .Where(l => l.Status != LoanStatus.Waiting)
                .ToListAsync(ct);
            foreach (var l in loans)
            {
                var label = NameOf(l.EmployeeId);
                if (l.DecidedAt is { } decidedAt)
                {
                    var action =
                        l.Status == LoanStatus.Rejected
                            ? ActivityAction.Rejected
                            : ActivityAction.Approved;
                    Add(decidedAt, l.DecidedBy, nameof(Loan), action, l.Id, label, l.DecisionNote);
                }

                if (l.PaidOutOn is { } paidOutOn)
                {
                    Add(
                        clock.ToInstant(paidOutOn, new TimeOnly(15, 0)),
                        l.DecidedBy,
                        nameof(Loan),
                        ActivityAction.PaidOut,
                        l.Id,
                        label
                    );
                }

                if (l.CompletedOn is { } completedOn)
                {
                    Add(
                        clock.ToInstant(completedOn, new TimeOnly(16, 0)),
                        l.DecidedBy,
                        nameof(Loan),
                        ActivityAction.Completed,
                        l.Id,
                        label
                    );
                }
            }
        }

        public async Task SeedExpensesAsync(CancellationToken ct)
        {
            var expenses = await db.Set<ExpenseRequest>()
                .AsNoTracking()
                .Where(e => e.Status != ExpenseRequestStatus.Waiting)
                .ToListAsync(ct);
            foreach (var e in expenses)
            {
                if (e.DecidedAt is { } decidedAt)
                {
                    var action =
                        e.Status == ExpenseRequestStatus.Rejected
                            ? ActivityAction.Rejected
                            : ActivityAction.Approved;
                    Add(
                        decidedAt,
                        e.DecidedBy,
                        nameof(ExpenseRequest),
                        action,
                        e.Id,
                        e.Title,
                        e.DecisionNote
                    );
                }

                if (e.PaidAt is { } paidAt)
                {
                    Add(
                        paidAt,
                        e.PaidBy,
                        nameof(ExpenseRequest),
                        ActivityAction.Paid,
                        e.Id,
                        e.Title
                    );
                }
            }
        }

        public async Task SeedDocumentsAndAssetsAsync(CancellationToken ct)
        {
            var docs = await db.Set<EmployeeDocument>()
                .AsNoTracking()
                .Where(d => d.Status != EmployeeDocumentStatus.Waiting && d.DecidedAt != null)
                .ToListAsync(ct);
            foreach (var d in docs)
            {
                var action =
                    d.Status == EmployeeDocumentStatus.Verified
                        ? ActivityAction.Verified
                        : ActivityAction.Rejected;
                Add(
                    d.DecidedAt!.Value,
                    d.DecidedBy,
                    nameof(EmployeeDocument),
                    action,
                    d.Id,
                    NameOf(d.EmployeeId),
                    d.RejectionReason ?? ""
                );
            }

            var assetReturns = await (
                from h in db.Set<AssetHistoryEntry>().AsNoTracking()
                join a in db.Set<Asset>().AsNoTracking() on h.AssetId equals a.Id
                where h.Kind == AssetHistoryKind.Returned
                select new
                {
                    h.AssetId,
                    h.OccurredAt,
                    h.ActorId,
                    h.Note,
                    a.Tag,
                }
            ).ToListAsync(ct);
            foreach (var r in assetReturns)
            {
                Add(
                    r.OccurredAt,
                    r.ActorId,
                    nameof(Asset),
                    ActivityAction.Returned,
                    r.AssetId,
                    r.Tag,
                    r.Note
                );
            }
        }

        public async Task SeedHiringAsync(CancellationToken ct)
        {
            var candidates = await db.Set<Candidate>()
                .AsNoTracking()
                .ToDictionaryAsync(c => c.Id, c => c.Name, ct);
            var offers = await db.Set<JobOffer>().AsNoTracking().ToListAsync(ct);
            foreach (var o in offers)
            {
                var label = candidates.GetValueOrDefault(o.CandidateId) ?? o.JobTitle;
                if (o.ReleasedAt is { } releasedAt)
                {
                    Add(
                        releasedAt,
                        o.ReleasedBy,
                        nameof(JobOffer),
                        ActivityAction.Released,
                        o.Id,
                        label
                    );
                }

                if (
                    o.RespondedAt is { } respondedAt
                    && o.Status is JobOfferStatus.Accepted or JobOfferStatus.Rejected
                )
                {
                    var action =
                        o.Status == JobOfferStatus.Accepted
                            ? ActivityAction.Accepted
                            : ActivityAction.Declined;
                    Add(
                        respondedAt,
                        o.ResponseRecordedBy,
                        nameof(JobOffer),
                        action,
                        o.Id,
                        label,
                        o.ResponseNote
                    );
                }
            }

            var hired = await db.Set<Candidate>()
                .AsNoTracking()
                .Where(c => c.HiredEmployeeId != null)
                .ToListAsync(ct);
            foreach (var c in hired)
            {
                Add(
                    c.UpdatedAt,
                    context.HrAdminId,
                    nameof(Candidate),
                    ActivityAction.Hired,
                    c.Id,
                    c.Name
                );
            }
        }

        public async Task SeedExitsAsync(CancellationToken ct)
        {
            var exits = await db.Set<ExitRequest>()
                .AsNoTracking()
                .Where(x => x.Status != ExitRequestStatus.Waiting && x.DecidedAt != null)
                .ToListAsync(ct);
            foreach (var x in exits)
            {
                var action =
                    x.Status == ExitRequestStatus.Approved
                        ? ActivityAction.Approved
                        : ActivityAction.Rejected;
                Add(
                    x.DecidedAt!.Value,
                    x.DecidedBy,
                    nameof(ExitRequest),
                    action,
                    x.Id,
                    NameOf(x.EmployeeId),
                    x.DecisionNote
                );
            }
        }

        private void Add(
            DateTimeOffset occurredAt,
            Guid? actorId,
            string entityType,
            ActivityAction action,
            Guid entityId,
            string label,
            string note = ""
        ) =>
            db.Add(
                new AuditEvent(
                    Clamp(occurredAt),
                    actorId,
                    actorId is { } id ? NameOf(id) : AuditEvent.SystemActorName,
                    ActivityLog.ActionCode(entityType, action),
                    entityType,
                    entityId,
                    label,
                    null,
                    note
                )
            );

        private string NameOf(Guid employeeId) =>
            _names.GetValueOrDefault(employeeId) ?? AuditEvent.SystemActorName;

        private DateTimeOffset Clamp(DateTimeOffset instant) =>
            instant <= _now ? instant : _now.AddMinutes(-1);

        private DateTimeOffset At(int workingDaysAgo, int hour, int minute) =>
            Clamp(clock.ToInstant(_calendar.Before(workingDaysAgo), new TimeOnly(hour, minute)));

        private static string Iso(DateOnly date) =>
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;
using PraiseRow = Tenure.Api.Features.Praise.Domain.Praise;

namespace Tenure.Api.Features.Notifications;

/// <summary>
/// The Notifications module's part of the demo story (09-demo.md SEED-60): six unread notifications
/// plus four read notifications older than WD-5 for each of the three demo people (Lina, Mateo, Amara).
/// Each one is read from the seeded record it names: its time is the time of the event that
/// created it (02-rules/notifications.md), its actor the person who caused it, and its display
/// values the ones the event's emitter writes. A missing record fails the seed.
/// </summary>
public sealed class NotificationsDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>After announcements and praise, before activity (API-41).</summary>
    public int Order => Demo.DemoSeedOrder.Notifications;

    /// <summary>
    /// A loan's payout has a date only; the audit trail records it at 15:00 local
    /// (<c>ActivityDemoSeed</c>), and its notification goes out with it.
    /// </summary>
    public static readonly TimeOnly PaidOutTime = new(15, 0);

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var run = new Run(db, clock, context);
        await run.SeedLinaAsync(ct);
        await run.SeedMateoAsync(ct);
        await run.SeedAmaraAsync(ct);
        await db.SaveChangesAsync(ct);
    }

    private sealed class Run(AppDbContext db, OrgClock clock, DemoSeedContext context)
    {
        private readonly DateTimeOffset _now = clock.Now;

        public async Task SeedLinaAsync(CancellationToken ct)
        {
            var lina = Person(2);

            // 6 unread (SEED-60): E4 waiting, praise from #1, A2, X1 waiting, Mateo's ID card, LN1 waiting.
            ExpenseSubmitted(lina, await ExpenseAsync("e4", ct));
            PraiseReceived(lina, await PraiseAsync("lina-from-1", ct));
            AnnouncementPosted(lina, await AnnouncementAsync("a2", ct));
            await ExitSubmittedAsync(lina, "x1", ct);
            await DocumentSubmittedAsync(lina, Person(14), "National ID card", ct);
            var ln1 = await LoanAsync("LN1", ct);
            Add(
                lina,
                NotificationKind.LoanSubmitted,
                nameof(Loan),
                ln1.Id,
                ln1.EmployeeId,
                ln1.CreatedAt
            );

            // 4 read, older than WD-5.
            AnnouncementPosted(lina, await AnnouncementAsync("a4", ct), readAfter: 45);
            var e12 = await ExpenseAsync("e12", ct);
            ExpensePaid(lina, e12, readAfter: 30);
            ExpenseDecided(lina, e12, readAfter: 25);
            LoanPaidOut(lina, await LoanAsync("LN4", ct), readAfter: 60);
        }

        public async Task SeedMateoAsync(CancellationToken ct)
        {
            var mateo = Person(14);

            // 6 unread (SEED-60): L1 waiting, C1 waiting, E2 waiting, praise from #2, CA1 task, L10 approved.
            var l1 = await LeaveAsync("l1", ct);
            Add(
                mateo,
                NotificationKind.LeaveSubmitted,
                nameof(LeaveRequest),
                l1.Id,
                l1.EmployeeId,
                l1.CreatedAt,
                values: LeaveValues(l1)
            );
            var c1 = await CorrectionAsync("c1", ct);
            Add(
                mateo,
                NotificationKind.CorrectionSubmitted,
                nameof(AttendanceCorrection),
                c1.Id,
                c1.EmployeeId,
                c1.CreatedAt,
                values: [("date", Iso(c1.Date))]
            );
            ExpenseSubmitted(mateo, await ExpenseAsync("e2", ct));
            PraiseReceived(mateo, await PraiseAsync("mateo-from-2", ct));
            await CandidateTaskAssignedAsync(mateo, ct);
            var l10 = await LeaveAsync("l10", ct);
            Add(
                mateo,
                NotificationKind.LeaveDecided,
                nameof(LeaveRequest),
                l10.Id,
                l10.DecidedBy,
                Required(l10.DecidedAt, "leave-request:l10 decided"),
                values: [.. LeaveValues(l10), ("decision", "approved")]
            );

            // 4 read, older than WD-5.
            AnnouncementPosted(mateo, await AnnouncementAsync("a4", ct), readAfter: 20);
            AnnouncementPosted(mateo, await AnnouncementAsync("a5", ct), readAfter: 40);
            ExpensePaid(mateo, await ExpenseAsync("e8", ct), readAfter: 35);
            LoanPaidOut(mateo, await LoanAsync("LN5", ct), readAfter: 50);
        }

        public async Task SeedAmaraAsync(CancellationToken ct)
        {
            var amara = Person(15);

            // 6 unread (SEED-60): praise from #14, mention in A4, E5 approved, Degree rejected, LN3 paid out, A1.
            PraiseReceived(amara, await PraiseAsync("amara-from-14", ct));
            await MentionedInCommentAsync(amara, "a4", "a4-amara-mention", ct);
            ExpenseDecided(amara, await ExpenseAsync("e5", ct));
            await DocumentDecidedAsync(amara, "Degree certificate", ct);
            LoanPaidOut(amara, await LoanAsync("LN3", ct));
            AnnouncementPosted(amara, await AnnouncementAsync("a1", ct));

            // 4 read, older than WD-5.
            AnnouncementPosted(amara, await AnnouncementAsync("a5", ct), readAfter: 30);
            var c2 = await CorrectionAsync("c2", ct);
            Add(
                amara,
                NotificationKind.CorrectionDecided,
                nameof(AttendanceCorrection),
                c2.Id,
                c2.DecidedBy,
                Required(c2.DecidedAt, "attendance-correction:c2 decided"),
                readAfter: 45,
                values:
                [
                    ("date", Iso(c2.Date)),
                    (
                        "decision",
                        c2.Status == AttendanceCorrectionStatus.Approved ? "approved" : "rejected"
                    ),
                ]
            );
            ExpensePaid(amara, await ExpenseAsync("e7", ct), readAfter: 20);
            AnnouncementPosted(amara, await AnnouncementAsync("a7", ct), readAfter: 60);
        }

        private void ExpenseSubmitted(Guid recipient, ExpenseRequest expense) =>
            Add(
                recipient,
                NotificationKind.ExpenseSubmitted,
                nameof(ExpenseRequest),
                expense.Id,
                expense.EmployeeId,
                expense.CreatedAt,
                values: [("title", expense.Title)]
            );

        private void ExpenseDecided(
            Guid recipient,
            ExpenseRequest expense,
            int? readAfter = null
        ) =>
            Add(
                recipient,
                NotificationKind.ExpenseDecided,
                nameof(ExpenseRequest),
                expense.Id,
                expense.DecidedBy,
                Required(expense.DecidedAt, $"expense {expense.Title} decided"),
                readAfter,
                ("title", expense.Title),
                (
                    "decision",
                    expense.Status == ExpenseRequestStatus.Rejected ? "rejected" : "approved"
                )
            );

        private void ExpensePaid(Guid recipient, ExpenseRequest expense, int? readAfter = null) =>
            Add(
                recipient,
                NotificationKind.ExpensePaid,
                nameof(ExpenseRequest),
                expense.Id,
                expense.PaidBy,
                Required(expense.PaidAt, $"expense {expense.Title} paid"),
                readAfter,
                ("title", expense.Title)
            );

        private void LoanPaidOut(Guid recipient, Loan loan, int? readAfter = null) =>
            Add(
                recipient,
                NotificationKind.LoanPaidOut,
                nameof(Loan),
                loan.Id,
                loan.DecidedBy,
                clock.ToInstant(Required(loan.PaidOutOn, "loan paid out"), PaidOutTime),
                readAfter
            );

        private void PraiseReceived(Guid recipient, PraiseRow praise) =>
            Add(
                recipient,
                NotificationKind.PraiseReceived,
                nameof(PraiseRow),
                praise.Id,
                praise.GiverId,
                praise.CreatedAt,
                values: [("badge", praise.Badge.ToString())]
            );

        private void AnnouncementPosted(
            Guid recipient,
            Announcement announcement,
            int? readAfter = null
        ) =>
            Add(
                recipient,
                NotificationKind.AnnouncementPosted,
                nameof(Announcement),
                announcement.Id,
                announcement.AuthorId,
                announcement.CreatedAt,
                readAfter,
                ("title", announcement.Title)
            );

        private async Task MentionedInCommentAsync(
            Guid recipient,
            string announcementKey,
            string commentKey,
            CancellationToken ct
        )
        {
            var announcement = await AnnouncementAsync(announcementKey, ct);
            var comment = await db.Set<AnnouncementComment>()
                .AsNoTracking()
                .SingleAsync(c => c.Id == Id($"announcement-comment:{commentKey}"), ct);
            Add(
                recipient,
                NotificationKind.MentionedInAnnouncement,
                nameof(Announcement),
                announcement.Id,
                comment.AuthorId,
                comment.CreatedAt,
                values: [("title", announcement.Title), ("commentId", comment.Id.ToString())]
            );
        }

        private async Task ExitSubmittedAsync(Guid recipient, string key, CancellationToken ct)
        {
            var exit = await db.Set<ExitRequest>()
                .AsNoTracking()
                .SingleAsync(x => x.Id == Id($"exit-request:{key}"), ct);
            var name = await NameAsync(exit.EmployeeId, ct);
            Add(
                recipient,
                NotificationKind.ExitSubmitted,
                nameof(ExitRequest),
                exit.Id,
                exit.FiledById,
                exit.CreatedAt,
                values:
                [
                    ("employeeName", name),
                    ("kind", exit.Kind == ExitKind.Resignation ? "resignation" : "termination"),
                ]
            );
        }

        private async Task DocumentSubmittedAsync(
            Guid recipient,
            Guid owner,
            string typeName,
            CancellationToken ct
        )
        {
            var document = await DocumentAsync(owner, typeName, ct);
            Add(
                recipient,
                NotificationKind.DocumentSubmitted,
                nameof(EmployeeDocument),
                document.Id,
                document.EmployeeId,
                document.CreatedAt,
                values: [("documentType", typeName)]
            );
        }

        private async Task DocumentDecidedAsync(Guid owner, string typeName, CancellationToken ct)
        {
            var document = await DocumentAsync(owner, typeName, ct);
            Add(
                owner,
                NotificationKind.DocumentDecided,
                nameof(EmployeeDocument),
                document.Id,
                document.DecidedBy,
                Required(document.DecidedAt, $"{typeName} decided"),
                values: [("documentType", typeName), ("decision", document.Status.ToString())]
            );
        }

        private async Task CandidateTaskAssignedAsync(Guid recipient, CancellationToken ct)
        {
            var task = await db.Set<CandidateTask>()
                .AsNoTracking()
                .SingleAsync(t => t.Id == Id("candidate-task:ca1-team-interview"), ct);
            var candidate = await db.Set<Candidate>()
                .AsNoTracking()
                .Where(c => c.Id == task.CandidateId)
                .Select(c => c.Name)
                .SingleAsync(ct);
            // Lina, the HR Admin, runs hiring in the demo story (09-demo.md §5.12).
            Add(
                recipient,
                NotificationKind.CandidateTaskAssigned,
                nameof(CandidateTask),
                task.Id,
                Person(2),
                task.CreatedAt,
                values: [("taskName", task.Name), ("candidateName", candidate)]
            );
        }

        private void Add(
            Guid recipientId,
            NotificationKind type,
            string entityType,
            Guid entityId,
            Guid? actorId,
            DateTimeOffset createdAt,
            int? readAfter = null,
            params (string Key, string Value)[] values
        )
        {
            var at = createdAt <= _now ? createdAt : _now;
            var notification = new Notification(
                recipientId,
                type,
                entityType,
                entityId,
                actorId,
                values.Length == 0 ? "{}" : Values(values),
                at
            );
            if (readAfter is { } minutes)
            {
                var readAt = at.AddMinutes(minutes);
                notification.MarkRead(readAt <= _now ? readAt : _now);
            }

            db.Add(notification);
        }

        private Task<ExpenseRequest> ExpenseAsync(string key, CancellationToken ct) =>
            db.Set<ExpenseRequest>()
                .AsNoTracking()
                .SingleAsync(r => r.Id == Id($"expense-request:{key}"), ct);

        private Task<Loan> LoanAsync(string key, CancellationToken ct) =>
            db.Set<Loan>().AsNoTracking().SingleAsync(l => l.Id == Id($"loan:{key}"), ct);

        private Task<LeaveRequest> LeaveAsync(string key, CancellationToken ct) =>
            db.Set<LeaveRequest>()
                .AsNoTracking()
                .SingleAsync(r => r.Id == Id($"leave-request:{key}"), ct);

        private Task<AttendanceCorrection> CorrectionAsync(string key, CancellationToken ct) =>
            db.Set<AttendanceCorrection>()
                .AsNoTracking()
                .SingleAsync(c => c.Id == Id($"attendance-correction:{key}"), ct);

        private Task<PraiseRow> PraiseAsync(string key, CancellationToken ct) =>
            db.Set<PraiseRow>().AsNoTracking().SingleAsync(p => p.Id == Id($"praise:{key}"), ct);

        private Task<Announcement> AnnouncementAsync(string key, CancellationToken ct) =>
            db.Set<Announcement>()
                .AsNoTracking()
                .SingleAsync(a => a.Id == Id($"announcement:{key}"), ct);

        // Documents are not registered by key; each demo person has one of each type.
        private Task<EmployeeDocument> DocumentAsync(
            Guid owner,
            string typeName,
            CancellationToken ct
        ) =>
            (
                from document in db.Set<EmployeeDocument>().AsNoTracking()
                join type in db.Set<DocumentType>() on document.DocumentTypeId equals type.Id
                where document.EmployeeId == owner && type.Name == typeName
                select document
            ).SingleAsync(ct);

        private Task<string> NameAsync(Guid employeeId, CancellationToken ct) =>
            db.Set<Employee>().Where(e => e.Id == employeeId).Select(e => e.Name).SingleAsync(ct);

        private static T Required<T>(T? value, string what)
            where T : struct =>
            value ?? throw new InvalidOperationException($"The demo story has no {what}.");

        private static (string, string)[] LeaveValues(LeaveRequest request) =>
            [("startDate", Iso(request.StartDate)), ("endDate", Iso(request.EndDate))];

        private Guid Person(int number) => context.Get($"employee:{number}");

        private Guid Id(string key) => context.Get(key);

        private static string Iso(DateOnly date) =>
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static string Values((string Key, string Value)[] pairs) =>
            JsonSerializer.Serialize(
                pairs.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal)
            );
    }
}

using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Praise.Domain;

namespace Tenure.Api.Features.Notifications;

/// <summary>
/// The Notifications module's part of the demo story (09-demo.md SEED-60): six unread notifications
/// plus four read notifications older than WD-5 for each of the three demo people (Amara, Mateo, Lina).
/// </summary>
public sealed class NotificationsDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>After announcements and praise, before activity (API-41).</summary>
    public int Order => 1200;

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var run = new Run(db, clock, context);
        await run.SeedAmaraAsync(ct);
        await run.SeedMateoAsync(ct);
        await run.SeedLinaAsync(ct);
        await db.SaveChangesAsync(ct);
    }

    private sealed class Run(AppDbContext db, OrgClock clock, DemoSeedContext context)
    {
        private readonly DemoCalendar _calendar = new(context.Today);
        private readonly DateTimeOffset _now = clock.Now;

        public async Task SeedAmaraAsync(CancellationToken ct)
        {
            var amara = Person(2);
            var exitId = await FindExitAsync(Person(43), ct);
            var docId = await FindDocumentAsync(Person(14), EmployeeDocumentStatus.Waiting, ct);

            // 6 unread (SEED-60): E4 waiting, praise from #1, A2, X1 waiting, Mateo's ID card, LN1 waiting.
            Add(
                amara,
                NotificationKind.ExpenseSubmitted,
                "ExpenseRequest",
                Id("expense-request:e4"),
                7,
                At(1, 14, 30),
                ("title", "Replacement laptop charger")
            );
            Add(
                amara,
                NotificationKind.PraiseReceived,
                nameof(Praise.Domain.Praise),
                Id("praise:amara-from-1"),
                1,
                At(1, 11, 15),
                ("badge", nameof(PraiseBadge.LeavingALegacy))
            );
            Add(
                amara,
                NotificationKind.AnnouncementPosted,
                nameof(Announcement),
                Id("announcement:a2"),
                1,
                At(1, 10, 0),
                ("title", "Welcome Oliver Bennett to the Web team")
            );
            Add(
                amara,
                NotificationKind.ExitSubmitted,
                nameof(ExitRequest),
                exitId,
                43,
                At(2, 11, 0)
            );
            Add(
                amara,
                NotificationKind.DocumentSubmitted,
                nameof(EmployeeDocument),
                docId,
                14,
                At(1, 15, 20),
                ("documentType", "National ID card")
            );
            Add(amara, NotificationKind.LoanSubmitted, "Loan", Id("loan:LN1"), 48, At(3, 13, 10));

            SeedAmaraRead(amara);
        }

        private void SeedAmaraRead(Guid amara)
        {
            AddRead(
                amara,
                NotificationKind.AnnouncementPosted,
                nameof(Announcement),
                Id("announcement:a4"),
                1,
                At(6, 16, 0),
                45,
                ("title", "All-hands recap")
            );
            AddRead(
                amara,
                NotificationKind.ExpensePaid,
                "ExpenseRequest",
                Id("expense-request:e12"),
                1,
                At(18, 11, 0),
                30,
                ("title", "Train and taxi")
            );
            AddRead(
                amara,
                NotificationKind.ExpenseDecided,
                "ExpenseRequest",
                Id("expense-request:e12"),
                1,
                At(21, 10, 30),
                25,
                ("title", "Train and taxi"),
                ("decision", "Approved")
            );
            AddRead(
                amara,
                NotificationKind.LoanPaidOut,
                "Loan",
                Id("loan:LN4"),
                1,
                At(25, 14, 0),
                60
            );
        }

        public async Task SeedMateoAsync(CancellationToken ct)
        {
            var mateo = Person(14);
            var l1 = await db.Set<LeaveRequest>()
                .AsNoTracking()
                .SingleAsync(r => r.Id == Id("leave-request:l1"), ct);
            var l10 = await db.Set<LeaveRequest>()
                .AsNoTracking()
                .SingleAsync(r => r.Id == Id("leave-request:l10"), ct);
            var c1 = await db.Set<AttendanceCorrection>()
                .AsNoTracking()
                .SingleAsync(c => c.Id == Id("attendance-correction:c1"), ct);
            var taskId = await FindCandidateTaskAsync(mateo, ct);

            // 6 unread (SEED-60): L1 waiting, C1 waiting, E2 waiting, praise from #2, CA1 task, L10 approved.
            Add(
                mateo,
                NotificationKind.LeaveSubmitted,
                nameof(LeaveRequest),
                l1.Id,
                15,
                At(2, 9, 30),
                ("startDate", Iso(l1.StartDate)),
                ("endDate", Iso(l1.EndDate))
            );
            Add(
                mateo,
                NotificationKind.CorrectionSubmitted,
                nameof(AttendanceCorrection),
                c1.Id,
                15,
                At(2, 9, 20),
                ("date", Iso(c1.Date))
            );
            Add(
                mateo,
                NotificationKind.ExpenseSubmitted,
                "ExpenseRequest",
                Id("expense-request:e2"),
                16,
                At(1, 13, 45),
                ("title", "Mechanical keyboard")
            );
            SeedMateoUnreadTail(mateo, taskId, l10);
            SeedMateoRead(mateo);
        }

        private void SeedMateoUnreadTail(Guid mateo, Guid taskId, LeaveRequest l10)
        {
            Add(
                mateo,
                NotificationKind.PraiseReceived,
                nameof(Praise.Domain.Praise),
                Id("praise:mateo-from-2"),
                2,
                At(2, 15, 0),
                ("badge", nameof(PraiseBadge.LeadershipImpact))
            );
            Add(
                mateo,
                NotificationKind.CandidateTaskAssigned,
                nameof(CandidateTask),
                taskId,
                2,
                At(3, 10, 0),
                ("taskName", "Team interview"),
                ("candidateName", "Sebastián Herrera")
            );
            Add(
                mateo,
                NotificationKind.LeaveDecided,
                nameof(LeaveRequest),
                l10.Id,
                13,
                At(3, 14, 0),
                ("startDate", Iso(l10.StartDate)),
                ("endDate", Iso(l10.EndDate)),
                ("decision", "Approved")
            );
        }

        private void SeedMateoRead(Guid mateo)
        {
            AddRead(
                mateo,
                NotificationKind.AnnouncementPosted,
                nameof(Announcement),
                Id("announcement:a4"),
                1,
                At(6, 16, 0),
                20,
                ("title", "All-hands recap")
            );
            AddRead(
                mateo,
                NotificationKind.AnnouncementPosted,
                nameof(Announcement),
                Id("announcement:a5"),
                2,
                At(10, 9, 15),
                40,
                ("title", "Leave policy update: carry forward up to 5 days")
            );
            AddRead(
                mateo,
                NotificationKind.ExpensePaid,
                "ExpenseRequest",
                Id("expense-request:e8"),
                2,
                At(30, 15, 0),
                35,
                ("title", "Train tickets")
            );
            AddRead(
                mateo,
                NotificationKind.LoanPaidOut,
                "Loan",
                Id("loan:LN5"),
                2,
                At(35, 11, 0),
                50
            );
        }

        public async Task SeedLinaAsync(CancellationToken ct)
        {
            var lina = Person(15);
            var a1 = await db.Set<Announcement>()
                .AsNoTracking()
                .SingleAsync(a => a.Id == Id("announcement:a1"), ct);
            var degreeDocId = await FindDocumentAsync(lina, EmployeeDocumentStatus.Rejected, ct);

            // 6 unread (SEED-60): praise from #14, mention in A4, E5 approved, Degree rejected, LN3 paid out, A1.
            Add(
                lina,
                NotificationKind.PraiseReceived,
                nameof(Praise.Domain.Praise),
                Id("praise:lina-from-14"),
                14,
                At(4, 14, 0),
                ("badge", nameof(PraiseBadge.TeamPlayer))
            );
            Add(
                lina,
                NotificationKind.MentionedInAnnouncement,
                nameof(Announcement),
                Id("announcement:a4"),
                14,
                At(6, 16, 20),
                ("title", "All-hands recap"),
                ("commentId", Id("announcement-comment:a4-lina-mention").ToString())
            );
            Add(
                lina,
                NotificationKind.ExpenseDecided,
                "ExpenseRequest",
                Id("expense-request:e5"),
                14,
                At(4, 11, 0),
                ("title", "USB-C dock"),
                ("decision", "Approved")
            );
            Add(
                lina,
                NotificationKind.DocumentDecided,
                nameof(EmployeeDocument),
                degreeDocId,
                2,
                At(6, 10, 0),
                ("documentType", "Degree certificate"),
                ("decision", "Rejected")
            );
            Add(lina, NotificationKind.LoanPaidOut, "Loan", Id("loan:LN3"), 2, At(12, 14, 30));
            Add(
                lina,
                NotificationKind.AnnouncementPosted,
                nameof(Announcement),
                a1.Id,
                2,
                _now.AddHours(-2),
                ("title", a1.Title)
            );

            await SeedLinaReadAsync(lina, ct);
        }

        private async Task SeedLinaReadAsync(Guid lina, CancellationToken ct)
        {
            var c2 = await db.Set<AttendanceCorrection>()
                .AsNoTracking()
                .SingleAsync(c => c.Id == Id("attendance-correction:c2"), ct);

            AddRead(
                lina,
                NotificationKind.AnnouncementPosted,
                nameof(Announcement),
                Id("announcement:a5"),
                2,
                At(10, 9, 15),
                30,
                ("title", "Leave policy update: carry forward up to 5 days")
            );
            AddRead(
                lina,
                NotificationKind.CorrectionDecided,
                nameof(AttendanceCorrection),
                c2.Id,
                14,
                At(14, 11, 30),
                45,
                ("date", Iso(c2.Date)),
                ("decision", "Rejected")
            );
            AddRead(
                lina,
                NotificationKind.ExpensePaid,
                "ExpenseRequest",
                Id("expense-request:e7"),
                2,
                At(20, 16, 0),
                20,
                ("title", "Team lunch after the release")
            );
            AddRead(
                lina,
                NotificationKind.AnnouncementPosted,
                nameof(Announcement),
                Id("announcement:a7"),
                2,
                At(23, 9, 30),
                60,
                ("title", "Thank you to the support team who worked on Founders' Day")
            );
        }

        private void Add(
            Guid recipientId,
            NotificationKind type,
            string entityType,
            Guid entityId,
            int actor,
            DateTimeOffset createdAt,
            params (string Key, string Value)[] values
        ) => Insert(recipientId, type, entityType, entityId, actor, createdAt, null, values);

        private void AddRead(
            Guid recipientId,
            NotificationKind type,
            string entityType,
            Guid entityId,
            int actor,
            DateTimeOffset createdAt,
            int readAfterMinutes,
            params (string Key, string Value)[] values
        ) =>
            Insert(
                recipientId,
                type,
                entityType,
                entityId,
                actor,
                createdAt,
                readAfterMinutes,
                values
            );

        private void Insert(
            Guid recipientId,
            NotificationKind type,
            string entityType,
            Guid entityId,
            int actor,
            DateTimeOffset createdAt,
            int? readAfterMinutes,
            (string Key, string Value)[] values
        )
        {
            var clamped = createdAt <= _now ? createdAt : _now.AddMinutes(-2);
            var json = values.Length == 0 ? "{}" : Values(values);
            var notification = new Notification(
                recipientId,
                type,
                entityType,
                entityId,
                Person(actor),
                json,
                clamped
            );
            if (readAfterMinutes is { } mins)
            {
                var readAt = clamped.AddMinutes(mins);
                notification.MarkRead(readAt <= _now ? readAt : _now);
            }

            db.Add(notification);
        }

        private async Task<Guid> FindExitAsync(Guid employeeId, CancellationToken ct) =>
            await db.Set<ExitRequest>()
                .AsNoTracking()
                .Where(x => x.EmployeeId == employeeId && x.Status == ExitRequestStatus.Waiting)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(ct)
            ?? Guid.CreateVersion7();

        private async Task<Guid> FindDocumentAsync(
            Guid employeeId,
            EmployeeDocumentStatus status,
            CancellationToken ct
        ) =>
            await db.Set<EmployeeDocument>()
                .AsNoTracking()
                .Where(d => d.EmployeeId == employeeId && d.Status == status)
                .Select(d => (Guid?)d.Id)
                .FirstOrDefaultAsync(ct)
            ?? Guid.CreateVersion7();

        private async Task<Guid> FindCandidateTaskAsync(Guid providerId, CancellationToken ct) =>
            await db.Set<CandidateTask>()
                .AsNoTracking()
                .Where(t => t.FeedbackProviderId == providerId)
                .Select(t => (Guid?)t.Id)
                .FirstOrDefaultAsync(ct)
            ?? Guid.CreateVersion7();

        private Guid Person(int number) => context.Get($"employee:{number}");

        private Guid Id(string key) => context.Get(key);

        private DateTimeOffset At(int workingDaysAgo, int hour, int minute) =>
            clock.ToInstant(_calendar.Before(workingDaysAgo), new TimeOnly(hour, minute));

        private static string Iso(DateOnly date) =>
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static string Values((string Key, string Value)[] pairs)
        {
            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (key, value) in pairs)
            {
                dict[key] = value;
            }

            return JsonSerializer.Serialize(dict);
        }
    }
}

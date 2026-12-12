using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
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
using Tenure.Api.Tests.Support;
using PraiseRow = Tenure.Api.Features.Praise.Domain.Praise;

namespace Tenure.Api.Tests.Features.Notifications;

[Trait("Kind", "Integration")]
public sealed class NotificationsDemoSeedTests
{
    [Fact]
    [Trait("Req", "SEED-60")]
    public async Task Demo_provisions_six_unread_and_four_older_read_notifications_per_demo_person()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2027, 6, 15, 16, 0, 0, TimeSpan.Zero);
        await using var api = new ApiFactory(
            await TestDatabase.SharedAsync(),
            new FakeTimeProvider(now)
        );
        await using var scope = api.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var created = await services
            .GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                OrganizationProfile.Demo,
                new NewOrganization
                {
                    Name = "Northstar Labs",
                    TimeZone = TestOrganization.TimeZone,
                    Currency = "USD",
                    DemoEndsAt = now.AddHours(4),
                },
                ct
            );
        using var tenant = services
            .GetRequiredService<TenantContext>()
            .Enter(created.OrganizationId);
        var db = services.GetRequiredService<AppDbContext>();
        var clock = services.GetRequiredService<OrgClock>();
        var wd5 = clock.ToInstant(new DemoCalendar(clock.Today).Before(5), TimeOnly.MinValue);

        var demoNumbers = new[] { "NSL-1002", "NSL-1014", "NSL-1015" };
        var people = await db.Set<Employee>()
            .Where(e => demoNumbers.Contains(e.EmployeeNumber))
            .ToListAsync(ct);
        Assert.Equal(3, people.Count);

        foreach (var person in people)
        {
            var rows = await db.Set<Notification>()
                .Where(n => n.RecipientId == person.Id)
                .ToListAsync(ct);
            Assert.Equal(6, rows.Count(n => n.ReadAt is null));
            Assert.Equal(4, rows.Count(n => n.ReadAt is not null));
            Assert.All(rows, n =>
            {
                Assert.True(n.CreatedAt <= now);
                if (n.ReadAt is { } readAt)
                {
                    Assert.True(n.CreatedAt < wd5);
                    Assert.True(readAt <= now);
                }
            });
            await AssertAtTheirEventsAsync(db, clock, rows, ct);
        }
    }

    // A notification is created by its event (02-rules/notifications.md), so it carries the
    // event's time and its target still exists.
    private static async Task AssertAtTheirEventsAsync(
        AppDbContext db,
        OrgClock clock,
        IEnumerable<Notification> rows,
        CancellationToken ct
    )
    {
        foreach (var row in rows)
        {
            var (from, to) = await EventWindowAsync(db, clock, row, ct);
            Assert.True(
                row.CreatedAt >= from && row.CreatedAt <= to,
                $"{row.Type} {row.EntityId} at {row.CreatedAt:O}, event {from:O} to {to:O}"
            );
        }
    }

    // The instant the notification's event happened, or the local day for a loan payout, which
    // has a date only.
    private static async Task<(DateTimeOffset From, DateTimeOffset To)> EventWindowAsync(
        AppDbContext db,
        OrgClock clock,
        Notification row,
        CancellationToken ct
    )
    {
        var id = row.EntityId;
        DateTimeOffset at = row.Type switch
        {
            NotificationKind.ExpenseSubmitted => (await Find<ExpenseRequest>()).CreatedAt,
            NotificationKind.ExpenseDecided => (await Find<ExpenseRequest>()).DecidedAt!.Value,
            NotificationKind.ExpensePaid => (await Find<ExpenseRequest>()).PaidAt!.Value,
            NotificationKind.LoanSubmitted => (await Find<Loan>()).CreatedAt,
            NotificationKind.LeaveSubmitted => (await Find<LeaveRequest>()).CreatedAt,
            NotificationKind.LeaveDecided => (await Find<LeaveRequest>()).DecidedAt!.Value,
            NotificationKind.CorrectionSubmitted => (await Find<AttendanceCorrection>()).CreatedAt,
            NotificationKind.CorrectionDecided => (await Find<AttendanceCorrection>())
                .DecidedAt!
                .Value,
            NotificationKind.DocumentSubmitted => (await Find<EmployeeDocument>()).CreatedAt,
            NotificationKind.DocumentDecided => (await Find<EmployeeDocument>()).DecidedAt!.Value,
            NotificationKind.ExitSubmitted => (await Find<ExitRequest>()).CreatedAt,
            NotificationKind.CandidateTaskAssigned => (await Find<CandidateTask>()).CreatedAt,
            NotificationKind.PraiseReceived => (await Find<PraiseRow>()).CreatedAt,
            NotificationKind.AnnouncementPosted => (await Find<Announcement>()).CreatedAt,
            NotificationKind.MentionedInAnnouncement => await MentionedAtAsync(),
            NotificationKind.LoanPaidOut => DateTimeOffset.MinValue,
            _ => throw new InvalidOperationException($"No event for {row.Type}."),
        };
        if (row.Type != NotificationKind.LoanPaidOut)
        {
            return (at, at);
        }

        var paidOutOn = (await Find<Loan>()).PaidOutOn!.Value;
        return (
            clock.ToInstant(paidOutOn, TimeOnly.MinValue),
            clock.ToInstant(paidOutOn.AddDays(1), TimeOnly.MinValue)
        );

        Task<TEntity> Find<TEntity>()
            where TEntity : class =>
            db.Set<TEntity>().AsNoTracking().SingleAsync(e => EF.Property<Guid>(e, "Id") == id, ct);

        async Task<DateTimeOffset> MentionedAtAsync()
        {
            using var values = JsonDocument.Parse(row.DisplayValues);
            var commentId = Guid.Parse(values.RootElement.GetProperty("commentId").GetString()!);
            return await db.Set<AnnouncementComment>()
                .Where(c => c.Id == commentId && c.AnnouncementId == id)
                .Select(c => c.CreatedAt)
                .SingleAsync(ct);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Leave;

[Trait("Kind", "Integration")]
public sealed class LeaveDemoSeedTests
{
    [Theory]
    [InlineData(2027, 3, 10)]
    [InlineData(2027, 1, 2)]
    [InlineData(2027, 2, 5)]
    public async Task Demo_creates_three_policies_valid_balances_and_no_full_leave_day_with_punches(
        int year,
        int month,
        int day
    )
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(year, month, day, 16, 0, 0, TimeSpan.Zero);
        await using var api = new ApiFactory(
            await TestDatabase.SharedAsync(),
            new FakeTimeProvider(now)
        );
        await using var scope = api.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var demo = await services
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
        using var tenant = services.GetRequiredService<TenantContext>().Enter(demo.OrganizationId);
        var db = services.GetRequiredService<AppDbContext>();
        var policies = await db.Set<LeavePolicy>().ToDictionaryAsync(p => p.Id, ct);
        Assert.Equal(3, policies.Count);
        var requests = await db.Set<LeaveRequest>().ToListAsync(ct);
        Assert.Equal(40, requests.Count);
        Assert.Equal(3, requests.Count(request => request.Status == LeaveRequestStatus.Waiting));
        await AssertSubmissionsAsync(db, requests, now, ct);

        var approved = requests
            .Where(request => request.Status == LeaveRequestStatus.Approved)
            .Select(request => request.Id)
            .ToHashSet();
        var halves = await db.Set<LeaveRequestDay>().ToListAsync(ct);
        var full = halves
            .Where(row => approved.Contains(row.LeaveRequestId))
            .GroupBy(row => (row.EmployeeId, row.Date))
            .Where(rows => rows.Count() == 2)
            .Select(rows => rows.Key)
            .ToHashSet();
        var attendance = await db.Set<AttendanceDay>().ToListAsync(ct);
        Assert.DoesNotContain(attendance, row => full.Contains((row.EmployeeId, row.Date)));
        await AssertBalancesValidAsync(
            db,
            services.GetRequiredService<IWorkCalendar>(),
            policies,
            requests,
            ct
        );
    }

    private static async Task AssertSubmissionsAsync(
        AppDbContext db,
        List<LeaveRequest> requests,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        // SEED-03: no seeded timestamp in the future.
        Assert.All(requests, request =>
        {
            Assert.True(request.CreatedAt <= now);
            Assert.True(request.DecidedAt is null || request.CreatedAt <= request.DecidedAt);
            Assert.True(request.CancelledAt is null || request.CreatedAt <= request.CancelledAt);
            Assert.True(request.DecidedAt is null || request.DecidedAt <= now);
            Assert.True(request.CancelledAt is null || request.CancelledAt <= now);
        });

        var amara = await db.Set<Employee>().SingleAsync(e => e.EmployeeNumber == "NSL-1015", ct);
        var amaraRequests = requests
            .Where(request => request.EmployeeId == amara.Id)
            .OrderByDescending(request => request.CreatedAt)
            .ThenByDescending(request => request.Id)
            .ToArray();
        Assert.Equal(4, amaraRequests.Length);
        Assert.Equal("Family visit", amaraRequests[0].Reason);
        Assert.Equal(
            new[]
            {
                LeaveRequestStatus.Waiting,
                LeaveRequestStatus.Approved,
                LeaveRequestStatus.Approved,
                LeaveRequestStatus.Approved,
            },
            amaraRequests.Select(request => request.Status)
        );
    }

    private static async Task AssertBalancesValidAsync(
        AppDbContext db,
        IWorkCalendar calendar,
        Dictionary<Guid, LeavePolicy> policies,
        List<LeaveRequest> requests,
        CancellationToken ct
    )
    {
        // SEED-31: no seeded paid request exceeds available balance on its dates.
        var adjustments = await db.Set<LeaveBalanceAdjustment>().ToListAsync(ct);
        Assert.True(adjustments.Count >= 2);
        var employees = await db.Set<Employee>().ToDictionaryAsync(e => e.Id, ct);
        var liveOwners = requests
            .Where(r => r.Status is LeaveRequestStatus.Waiting or LeaveRequestStatus.Approved)
            .Select(r => (r.EmployeeId, r.LeavePolicyId))
            .Distinct();
        foreach (var (employeeId, policyId) in liveOwners)
        {
            if (PolicyTerms.Of(policies[policyId]) is not { } terms)
            {
                continue;
            }

            var personLeave = await PersonLeave.LoadAsync(db, calendar, employeeId, ct);
            var days = personLeave.LiveDays(policyId);
            if (days.Count == 0)
            {
                continue;
            }

            var until = days.Max(d => d.Date);
            var ledger = LeaveRules.Ledger(
                terms,
                new EmploymentWindow(
                    employees[employeeId].JoiningDate,
                    employees[employeeId].EndDate
                ),
                personLeave.Statement(policyId),
                days,
                until,
                withWaiting: true
            );
            Assert.Null(LeaveRules.FirstShortfall(ledger, days.Min(d => d.Date), until));
        }
    }
}

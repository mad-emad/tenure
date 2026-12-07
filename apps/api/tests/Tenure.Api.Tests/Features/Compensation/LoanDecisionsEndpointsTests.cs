using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Compensation;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Compensation.Loans;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>
/// Loan decision workflow, automatic approval, sole-Admin payment steps, daily task and ended
/// owners (LOAN-12 to LOAN-19, LOAN-22, LOAN-23, X-47, D64).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class LoanDecisionsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "LOAN-15")]
    public async Task Approve_pay_out_and_complete_progresses_and_locks_fields()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff", joiningDate: org.Today.AddDays(-10));
        var typeId = await org.AddLoanTypeAsync("Salary advance", ct: Ct);
        using var staff = await AuthedClient.ForAsync(sam, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await staff.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = typeId,
                amount = 2_000m,
                reason = "Deposit",
            },
            Ct
        );
        var loan = await created.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        await admin.PostAsJsonAsync(
            $"/api/v1/loans/{loan!.Id}/approve",
            new { note = "Looks good" },
            Ct
        );
        await AssertLockedAfterApprovalAsync(staff, admin, loan.Id, typeId);

        // LOAN-23: ending employment still lets Admin progress the loan.
        await org.EndEmploymentAsync(sam, org.Today.AddDays(-1), Ct);

        using var paidOut = await admin.PostAsync(
            $"/api/v1/loans/{loan.Id}/mark-paid-out",
            null,
            Ct
        );
        var afterPaid = await paidOut.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal((LoanStatus.PaidOut, org.Today), (afterPaid!.Status, afterPaid.PaidOutOn));

        using var completed = await admin.PostAsync(
            $"/api/v1/loans/{loan.Id}/mark-completed",
            null,
            Ct
        );
        var afterDone = await completed.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal((LoanStatus.Completed, org.Today), (afterDone!.Status, afterDone.CompletedOn));
        await AssertOwnerNotificationsAsync(org, loan.Id, sam.Id);
    }

    private static async Task AssertOwnerNotificationsAsync(
        TestOrganization org,
        Guid loanId,
        Guid ownerId
    )
    {
        var types = await org.ReadAsync(db =>
            db.Set<Notification>()
                .Where(n => n.EntityId == loanId && n.RecipientId == ownerId)
                .OrderBy(n => n.CreatedAt)
                .ThenBy(n => n.Id)
                .Select(n => n.Type)
                .ToListAsync(Ct)
        );
        Assert.Equal([NotificationKind.LoanDecided, NotificationKind.LoanPaidOut], types);
    }

    [Fact]
    [Trait("Req", "LOAN-16")]
    public async Task Reject_requires_reason_is_final_and_blocks_own_loan_when_other_admin_exists()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var secondAdmin = await org.AddPersonAsync(
            Ct,
            "Avery Admin",
            admin: true,
            joiningDate: org.Today.AddDays(-10)
        );
        var typeId = await org.AddLoanTypeAsync("Personal loan", ct: Ct);
        using var admin1 = await AuthedClient.ForAsync(org.Admin, Ct);
        using var admin2 = await AuthedClient.ForAsync(secondAdmin, Ct);

        using var created = await admin1.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = typeId,
                amount = 3_000m,
                reason = "Renovation",
            },
            Ct
        );
        var loan = await created.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal(LoanStatus.Waiting, loan!.Status);

        await Problems.AssertAsync(
            await admin1.PostAsJsonAsync($"/api/v1/loans/{loan.Id}/approve", new { }, Ct),
            HttpStatusCode.Forbidden,
            "compensation.own_request"
        );
        await Problems.AssertAsync(
            await admin2.PostAsJsonAsync(
                $"/api/v1/loans/{loan.Id}/reject",
                new { reason = "  " },
                Ct
            ),
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );

        using var rejected = await admin2.PostAsJsonAsync(
            $"/api/v1/loans/{loan.Id}/reject",
            new { reason = "Over policy cap" },
            Ct
        );
        var after = await rejected.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal((LoanStatus.Rejected, "Over policy cap"), (after!.Status, after.DecisionNote));

        await Problems.AssertAsync(
            await admin2.PostAsJsonAsync($"/api/v1/loans/{loan.Id}/approve", new { }, Ct),
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
    }

    [Fact]
    [Trait("Req", "LOAN-13")]
    public async Task Sole_admin_loan_auto_approves_and_sole_admin_can_record_payment_steps()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var typeId = await org.AddLoanTypeAsync("Salary advance", ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await admin.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = typeId,
                amount = 1_000m,
                reason = "Urgent",
            },
            Ct
        );
        var loan = await created.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal(
            (LoanStatus.Approved, true, true),
            (loan!.Status, loan.ApprovedAutomatically, loan.Can.MarkPaidOut)
        );
        Assert.Null(loan.DecidedBy);
        Assert.Empty(
            await org.ReadAsync(db =>
                db.Set<Notification>().Where(n => n.EntityId == loan.Id).ToListAsync(Ct)
            )
        );

        using var paid = await admin.PostAsync($"/api/v1/loans/{loan.Id}/mark-paid-out", null, Ct);
        var afterPaid = await paid.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal((LoanStatus.PaidOut, true), (afterPaid!.Status, afterPaid.Can.MarkCompleted));

        using var done = await admin.PostAsync($"/api/v1/loans/{loan.Id}/mark-completed", null, Ct);
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);

        await AssertSoleAdminAuditNotesAsync(org, loan.Id);
    }

    [Fact]
    [Trait("Req", "X-47")]
    public async Task Daily_task_auto_approves_orphaned_waiting_loan_idempotently()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var secondAdmin = await org.AddPersonAsync(
            Ct,
            "Avery Admin",
            admin: true,
            joiningDate: org.Today.AddDays(-10)
        );
        var typeId = await org.AddLoanTypeAsync("Personal loan", ct: Ct);
        using var admin1 = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await admin1.PostAsJsonAsync(
            "/api/v1/me/loans",
            new
            {
                loanTypeId = typeId,
                amount = 900m,
                reason = "Bridge",
            },
            Ct
        );
        var loan = await created.Content.ReadFromJsonAsync<LoanResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal(LoanStatus.Waiting, loan!.Status);

        await org.EndEmploymentAsync(secondAdmin, org.Today.AddDays(-1), Ct);
        await using var scope = org.Api.Services.CreateAsyncScope();
        using var entered = scope.ServiceProvider.GetRequiredService<TenantContext>().Enter(org.Id);
        var task = scope
            .ServiceProvider.GetServices<Tenure.Api.Common.Contracts.IDailyTask>()
            .OfType<CompensationDailyTask>()
            .Single();
        await task.RunAsync(org.Id, org.Today, Ct);
        await task.RunAsync(org.Id, org.Today, Ct);

        Assert.Equal(
            1,
            await org.ReadAsync(db =>
                db.Set<AuditEvent>()
                    .CountAsync(
                        e => e.EntityId == loan.Id && e.Action == "approval.auto-approved",
                        Ct
                    )
            )
        );
    }

    private static async Task AssertLockedAfterApprovalAsync(
        HttpClient staff,
        HttpClient admin,
        Guid loanId,
        Guid typeId
    )
    {
        await Problems.AssertAsync(
            await staff.PutAsJsonAsync(
                $"/api/v1/loans/{loanId}",
                new
                {
                    loanTypeId = typeId,
                    amount = 3_000m,
                    reason = "Changed",
                },
                Ct
            ),
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
        await Problems.AssertAsync(
            await staff.PostAsync($"/api/v1/loans/{loanId}/withdraw", null, Ct),
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
        await Problems.AssertAsync(
            await admin.PostAsync($"/api/v1/loans/{loanId}/mark-completed", null, Ct),
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
    }

    private static async Task AssertSoleAdminAuditNotesAsync(TestOrganization org, Guid loanId)
    {
        var notes = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == loanId)
                .OrderBy(e => e.OccurredAt)
                .Select(e => new { e.Action, e.Note })
                .ToListAsync(Ct)
        );
        Assert.Contains(notes, n =>
            string.Equals(n.Action, "approval.auto-approved", StringComparison.Ordinal)
            && string.Equals(n.Note, CompensationRules.AutoApprovalNote, StringComparison.Ordinal)
        );
        Assert.Contains(notes, n =>
            string.Equals(n.Action, "loan.paid-out", StringComparison.Ordinal)
            && string.Equals(
                n.Note,
                CompensationRules.RecordedByRequesterNote,
                StringComparison.Ordinal
            )
        );
        Assert.Contains(notes, n =>
            string.Equals(n.Action, "loan.completed", StringComparison.Ordinal)
            && string.Equals(
                n.Note,
                CompensationRules.RecordedByRequesterNote,
                StringComparison.Ordinal
            )
        );
    }
}

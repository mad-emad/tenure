using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// The steps of an expense request that the system takes when nobody else may (EXP-24, X-47),
/// and the routing of its notifications (EXP-26, NTF-07).
/// </summary>
internal static class ExpenseApproval
{
    /// <summary>
    /// X-47, run when a request is filed and whenever it enters a state that waits for someone:
    /// a Waiting request nobody but its owner could decide is approved, and an Approved request
    /// no Admin but its owner could mark paid is marked paid. Each step records no decider, the
    /// fixed note and <c>approval.auto-approved</c>, and sends no notification. Returns whether
    /// a step was taken; the caller saves.
    /// </summary>
    public static async Task<bool> TakeAutomaticStepsAsync(
        Access access,
        OrgClock clock,
        IActivityLog activity,
        ExpenseRequest request,
        CancellationToken ct
    )
    {
        var took = false;
        if (
            request.Status == ExpenseRequestStatus.Waiting
            && (
                await access.EligibleDecidersAsync(
                    DecisionKind.ExpenseClaim,
                    request.EmployeeId,
                    ct
                )
            ).Count == 0
        )
        {
            request.ApproveAutomatically(clock.Now, ExpensesRules.AutoApprovalNote);
            activity.Record(
                ActivityAction.AutoApproved,
                request,
                new ActivityDetails(
                    [new FieldChange("status", "Waiting", "Approved")],
                    ExpensesRules.AutoApprovalNote
                )
            );
            took = true;
        }

        if (
            request.Status == ExpenseRequestStatus.Approved
            && (
                await access.EligibleDecidersAsync(
                    DecisionKind.ExpensePayment,
                    request.EmployeeId,
                    ct
                )
            ).Count == 0
        )
        {
            request.MarkPaidAutomatically(clock.Now);
            activity.Record(
                ActivityAction.AutoApproved,
                request,
                new ActivityDetails(
                    [new FieldChange("status", "Approved", "Paid")],
                    ExpensesRules.AutoApprovalNote
                )
            );
            took = true;
        }

        return took;
    }

    /// <summary>NTF-07: the manager when they may decide, otherwise every eligible Admin.</summary>
    public static async Task NotifyApproversAsync(
        AppDbContext db,
        Access access,
        INotifier notifier,
        ExpenseRequest request,
        CancellationToken ct
    )
    {
        var deciders = await access.EligibleDecidersAsync(
            DecisionKind.ExpenseClaim,
            request.EmployeeId,
            ct
        );
        var managerId = await db.Set<Employee>()
            .Where(e => e.Id == request.EmployeeId)
            .Select(e => e.ReportingManagerId)
            .SingleAsync(ct);
        var recipients =
            managerId is { } manager && deciders.Contains(manager) ? [manager] : deciders;
        foreach (var recipient in recipients)
        {
            notifier.Notify(recipient, NotificationKind.ExpenseSubmitted, Target(request));
        }
    }

    public static NotificationTarget Target(ExpenseRequest request) =>
        new(
            nameof(ExpenseRequest),
            request.Id,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["title"] = request.Title }
        );

    public static NotificationTarget DecidedTarget(ExpenseRequest request) =>
        new(
            nameof(ExpenseRequest),
            request.Id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["title"] = request.Title,
                ["decision"] =
                    request.Status == ExpenseRequestStatus.Approved ? "approved" : "rejected",
            }
        );
}

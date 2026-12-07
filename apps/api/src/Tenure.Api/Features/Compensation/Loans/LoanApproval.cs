using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// The automatic approval of X-47 for loans (LOAN-13) and the routing of loan notifications
/// (LOAN-22, NTF): every eligible Admin hears of a new Waiting loan; the owner hears of approval,
/// rejection and paying out.
/// </summary>
internal static class LoanApproval
{
    /// <summary>The kind of decision of approving or rejecting (AUTHZ-11).</summary>
    public const DecisionKind Decision = DecisionKind.Loan;

    /// <summary>The kind of the Paid out and Completed steps, with the sole-Admin exception (AUTHZ-14).</summary>
    public const DecisionKind Payment = DecisionKind.LoanPayment;

    /// <summary>
    /// A loan that has just entered Waiting: approved by the system at once when no Admin other
    /// than the owner may decide it, with no decider, the fixed note, the
    /// <c>approval.auto-approved</c> event and no notification; otherwise every eligible Admin is
    /// notified.
    /// </summary>
    public static async Task RouteAsync(
        Access access,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        Loan loan,
        CancellationToken ct
    )
    {
        var deciders = await access.EligibleDecidersAsync(Decision, loan.EmployeeId, ct);
        if (deciders.Count == 0)
        {
            ApproveAutomatically(clock, activity, loan);
            return;
        }

        foreach (var admin in deciders)
        {
            notifier.Notify(admin, NotificationKind.LoanSubmitted, Target(loan));
        }
    }

    public static void ApproveAutomatically(OrgClock clock, IActivityLog activity, Loan loan)
    {
        loan.ApproveAutomatically(clock.Now, CompensationRules.AutoApprovalNote);
        activity.Record(ActivityAction.AutoApproved, loan, CompensationRules.AutoApprovalNote);
    }

    public static NotificationTarget Target(Loan loan) => new(nameof(Loan), loan.Id);

    public static NotificationTarget DecidedTarget(Loan loan) =>
        new(
            nameof(Loan),
            loan.Id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["decision"] = loan.Status == LoanStatus.Approved ? "approved" : "rejected",
            }
        );
}

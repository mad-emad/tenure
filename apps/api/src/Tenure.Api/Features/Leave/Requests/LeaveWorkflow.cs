using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Requests;

internal static class LeaveWorkflow
{
    public const string AutomaticApprovalNote = "Approved automatically: no other approver";

    public static void ApproveAutomatically(
        LeaveRequest request,
        OrgClock clock,
        IActivityLog activity
    )
    {
        request.ApproveAutomatically(clock.Now, AutomaticApprovalNote);
        activity.Record(ActivityAction.AutoApproved, request, AutomaticApprovalNote);
    }

    public static void NotifyDecision(INotifier notifier, LeaveRequest request, string decision) =>
        notifier.Notify(
            request.EmployeeId,
            NotificationKind.LeaveDecided,
            Target(request, decision)
        );

    public static async Task NotifyApproversAsync(
        AppDbContext db,
        INotifier notifier,
        LeaveRequest request,
        IReadOnlyList<Guid> deciders,
        CancellationToken ct
    )
    {
        var manager = await db.Set<Employee>()
            .Where(person => person.Id == request.EmployeeId)
            .Select(person => person.ReportingManagerId)
            .SingleAsync(ct);
        var recipients = manager is { } id && deciders.Contains(id) ? [id] : deciders;
        foreach (var recipient in recipients)
        {
            notifier.Notify(recipient, NotificationKind.LeaveSubmitted, Target(request));
        }
    }

    public static NotificationTarget Target(LeaveRequest request, string? decision = null)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["startDate"] = FormattableString.Invariant($"{request.StartDate:yyyy-MM-dd}"),
            ["endDate"] = FormattableString.Invariant($"{request.EndDate:yyyy-MM-dd}"),
        };
        if (decision is not null)
        {
            fields["decision"] = decision;
        }

        return new NotificationTarget(nameof(LeaveRequest), request.Id, fields);
    }
}

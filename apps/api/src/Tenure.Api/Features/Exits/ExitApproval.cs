using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits.Domain;

namespace Tenure.Api.Features.Exits;

/// <summary>
/// Shared exit helpers: demo-person protection (DEMO-22), X-47 automatic approval (EXIT-10),
/// and exit notifications (EXIT-33).
/// </summary>
internal static class ExitApproval
{
    public static async Task EnsureNoWaitingRequestAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    )
    {
        if (
            await db.Set<ExitRequest>()
                .AnyAsync(
                    e => e.EmployeeId == employeeId && e.Status == ExitRequestStatus.Waiting,
                    ct
                )
        )
        {
            throw DomainException.Taken("employeeId");
        }
    }

    public static async Task<bool> IsDemoPersonAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    )
    {
        var organization = await db
            .CurrentOrganization.AsNoTracking()
            .Select(o => new
            {
                o.IsDemo,
                o.DemoAdminId,
                o.DemoTeamLeadId,
                o.DemoContributorId,
            })
            .SingleAsync(ct);
        return organization.IsDemo
            && (
                organization.DemoAdminId == employeeId
                || organization.DemoTeamLeadId == employeeId
                || organization.DemoContributorId == employeeId
            );
    }

    public static async Task EnsureNotDemoPersonAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    )
    {
        if (await IsDemoPersonAsync(db, employeeId, ct))
        {
            throw DemoRestrictions.PersonProtected();
        }
    }

    /// <summary>
    /// X-47 for exits (EXIT-10): when no eligible Admin may decide a Waiting request, the system
    /// approves it and ends employment in the same transaction. Skips past-dated requests (EXIT-11)
    /// and demo people (DEMO-22); when <paramref name="skipIfBlocked"/> is true (orphaned sweep),
    /// skips requests blocked by last-Admin / last-compensation-holder rather than failing an
    /// unrelated People change.
    /// </summary>
    public static async Task<bool> TryAutoApproveAsync(
        AppDbContext db,
        Access access,
        IEmployeeDirectory directory,
        OrgClock clock,
        IActivityLog activity,
        ExitRequest request,
        bool skipIfBlocked,
        CancellationToken ct
    )
    {
        if (request.Status != ExitRequestStatus.Waiting)
        {
            return false;
        }

        var deciders = await access.EligibleDecidersAsync(
            DecisionKind.Exit,
            request.EmployeeId,
            ct,
            request.FiledById
        );
        if (deciders.Count > 0)
        {
            return false;
        }

        if (!ExitsRules.CanApproveOnDate(request.LastWorkingDate, clock.Today))
        {
            return false;
        }

        if (await IsDemoPersonAsync(db, request.EmployeeId, ct))
        {
            return false;
        }

        try
        {
            await directory.EnsureMayLeaveAsync(request.EmployeeId, ct);
        }
        catch (DomainException) when (skipIfBlocked)
        {
            return false;
        }

        request.ApproveAutomatically(clock.Now, clock.Today, ExitsRules.AutoApprovalNote);
        await directory.EndEmploymentAsync(
            request.EmployeeId,
            request.LastWorkingDate,
            ExitsRules.EndReasonFor(request.Kind),
            ct
        );
        activity.Record(
            ActivityAction.AutoApproved,
            request,
            new ActivityDetails(
                [new FieldChange("status", "Waiting", "Approved")],
                ExitsRules.AutoApprovalNote
            )
        );
        return true;
    }

    /// <summary>EXIT-33: a new Waiting exit notifies every eligible Admin except the filer.</summary>
    public static async Task NotifySubmittedAsync(
        Access access,
        INotifier notifier,
        ExitRequest request,
        string employeeName,
        CancellationToken ct
    )
    {
        var recipients = await access.EligibleDecidersAsync(
            DecisionKind.Exit,
            request.EmployeeId,
            ct,
            request.FiledById
        );
        var target = Target(request, employeeName);
        foreach (var recipient in recipients)
        {
            notifier.Notify(recipient, NotificationKind.ExitSubmitted, target);
        }
    }

    /// <summary>
    /// EXIT-33: a decision notifies only the filer (for a resignation that is the employee; for a
    /// termination that is the proposing Admin — the leaving employee is never notified).
    /// </summary>
    public static void NotifyDecided(
        INotifier notifier,
        ExitRequest request,
        string employeeName
    ) =>
        notifier.Notify(
            request.FiledById,
            NotificationKind.ExitDecided,
            new NotificationTarget(
                nameof(ExitRequest),
                request.Id,
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["employeeName"] = employeeName,
                    ["kind"] = KindLabel(request.Kind),
                    ["decision"] =
                        request.Status == ExitRequestStatus.Approved ? "approved" : "rejected",
                }
            )
        );

    private static NotificationTarget Target(ExitRequest request, string employeeName) =>
        new(
            nameof(ExitRequest),
            request.Id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["employeeName"] = employeeName,
                ["kind"] = KindLabel(request.Kind),
            }
        );

    private static string KindLabel(ExitKind kind) =>
        kind == ExitKind.Resignation ? "resignation" : "termination";
}

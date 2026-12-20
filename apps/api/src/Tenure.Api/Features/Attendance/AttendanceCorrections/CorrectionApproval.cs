using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary>
/// Applying an approved correction (02-rules/attendance.md ATT-55), shared by a person's approval
/// and the automatic one of X-47, and the routing of its notifications (NTF-07, NTF-08).
/// </summary>
internal static class CorrectionApproval
{
    /// <summary>
    /// Checks again that the correction can be applied, then replaces the day's punches with the
    /// proposed ones (source Correction). Returns the audit details: the removed and inserted
    /// punches. The caller holds the employee's row lock (DM-157) and saves.
    /// </summary>
    public static async Task<ActivityDetails> ApplyAsync(
        AppDbContext db,
        OrgClock clock,
        AttendanceCorrection correction,
        CancellationToken ct
    )
    {
        var date = correction.Date;
        var window = await AttendanceWrites.WindowAsync(db, correction.EmployeeId, ct);
        var data = await AttendanceData.LoadAsync(
            db,
            window,
            date.AddDays(-1),
            date.AddDays(1),
            ct
        );
        var schedule = data.Schedule(correction.EmployeeId);
        var reason = ConflictReason(
            schedule,
            data.Leave(correction.EmployeeId, date),
            correction,
            clock
        );
        if (reason is not null)
        {
            throw new DomainException(AttendanceErrors.CorrectionConflict, reason);
        }

        var (day, existing) = await AttendanceWrites.LoadDayAsync(
            db,
            correction.EmployeeId,
            date,
            ct
        );
        if (day is null)
        {
            day = new AttendanceDay(correction.EmployeeId, date);
            db.Add(day);
        }

        db.RemoveRange(existing);
        AttendancePunch[] inserted =
        [
            new(day.Id, PunchKind.CheckIn, correction.ProposedCheckIn, PunchSource.Correction),
            new(day.Id, PunchKind.CheckOut, correction.ProposedCheckOut, PunchSource.Correction),
        ];
        db.AddRange(inserted);
        return new ActivityDetails([
            new FieldChange(
                "punches",
                AttendanceWrites.Describe(existing, clock),
                AttendanceWrites.Describe(inserted, clock)
            ),
        ]);
    }

    /// <summary>Why a correction can no longer be applied as filed, or null (ATT-55).</summary>
    public static string? ConflictReason(
        PersonSchedule schedule,
        LeavePortion leave,
        AttendanceCorrection correction,
        OrgClock clock
    )
    {
        var date = correction.Date;
        if (!schedule.IsEmployedOn(date))
        {
            return "The date is outside the person's employment.";
        }

        if (schedule.ShiftOn(date) is null)
        {
            return "No shift is in force on this date.";
        }

        if (leave == LeavePortion.Full)
        {
            return "Approved leave on this date.";
        }

        // A shift edited since filing may move a proposed time to another work date (ATT-06).
        if (
            schedule.WorkDate(correction.ProposedCheckIn, clock.Zone) != date
            || schedule.WorkDate(correction.ProposedCheckOut, clock.Zone) != date
        )
        {
            return "A proposed time now belongs to another work date.";
        }

        return null;
    }

    /// <summary>
    /// X-47: when nobody may decide, the system approves at once, with no decider, the fixed note
    /// and the <c>approval.auto-approved</c> event, and no notification (NTF-08). A correction
    /// whose approval check fails stays Waiting. Returns whether it was approved.
    /// </summary>
    public static async Task<bool> TryApproveAutomaticallyAsync(
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        AttendanceCorrection correction,
        CancellationToken ct
    )
    {
        try
        {
            var details = await ApplyAsync(db, clock, correction, ct);
            correction.ApproveAutomatically(clock.Now, AttendanceRules.AutoApprovalNote);
            activity.Record(
                ActivityAction.AutoApproved,
                correction,
                details with
                {
                    Note = AttendanceRules.AutoApprovalNote,
                }
            );
            return true;
        }
        catch (DomainException e) when (e.Error == AttendanceErrors.CorrectionConflict)
        {
            return false;
        }
    }

    /// <summary>NTF-07: the manager when they may decide, otherwise every eligible Admin.</summary>
    public static async Task NotifyApproversAsync(
        AppDbContext db,
        INotifier notifier,
        IReadOnlyList<Guid> deciders,
        AttendanceCorrection correction,
        CancellationToken ct
    )
    {
        var managerId = await db.Set<Employee>()
            .Where(e => e.Id == correction.EmployeeId)
            .Select(e => e.ReportingManagerId)
            .SingleAsync(ct);
        var recipients =
            managerId is { } manager && deciders.Contains(manager) ? [manager] : deciders;
        foreach (var recipient in recipients)
        {
            notifier.Notify(recipient, NotificationKind.CorrectionSubmitted, Target(correction));
        }
    }

    /// <summary>The correction's date, and once it is decided the decision, which the person reads.</summary>
    public static NotificationTarget Target(AttendanceCorrection correction)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["date"] = correction.Date.ToString(
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture
            ),
        };
        if (DecisionOf(correction.Status) is { } decision)
        {
            values["decision"] = decision;
        }

        return new(nameof(AttendanceCorrection), correction.Id, values);
    }

    private static string? DecisionOf(AttendanceCorrectionStatus status) =>
        status switch
        {
            AttendanceCorrectionStatus.Approved => "approved",
            AttendanceCorrectionStatus.Rejected => "rejected",
            _ => null,
        };

    /// <summary>The kind of decision of every correction (AUTHZ-11).</summary>
    public const DecisionKind Kind = DecisionKind.AttendanceCorrection;
}

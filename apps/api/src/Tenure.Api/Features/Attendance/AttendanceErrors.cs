using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.Attendance;

/// <summary>The Attendance codes of the catalogue (05-architecture.md §3.5).</summary>
public static class AttendanceErrors
{
    public static readonly ErrorCode OutsideEmployment = ErrorCode.Rule(
        "attendance.outside_employment",
        "This date is outside the person's employment."
    );

    public static readonly ErrorCode NoShift = ErrorCode.Rule(
        "attendance.no_shift",
        "No shift is in force on this date."
    );

    public static readonly ErrorCode LeaveDay = ErrorCode.Conflict(
        "attendance.leave_day",
        "This day is approved leave. Cancel the leave first."
    );

    public static readonly ErrorCode AlreadyCheckedIn = ErrorCode.Conflict(
        "attendance.already_checked_in",
        "You are already checked in."
    );

    public static readonly ErrorCode NotCheckedIn = ErrorCode.Conflict(
        "attendance.not_checked_in",
        "You are not checked in."
    );

    public static readonly ErrorCode InvalidSequence = ErrorCode.Rule(
        "attendance.invalid_sequence",
        "Check-ins and check-outs must alternate, starting with a check-in, at increasing times."
    );

    public static readonly ErrorCode PunchOutsideWorkDate = ErrorCode.Rule(
        "attendance.punch_outside_work_date",
        "This time belongs to another work date."
    );

    public static readonly ErrorCode PunchInFuture = ErrorCode.Rule(
        "attendance.punch_in_future",
        "This time is in the future."
    );

    public static readonly ErrorCode CorrectionConflict = ErrorCode.Conflict(
        "attendance.correction_conflict",
        "This correction can no longer be applied as filed."
    );
}

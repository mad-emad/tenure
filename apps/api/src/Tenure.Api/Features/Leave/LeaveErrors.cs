using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.Leave;

/// <summary>
/// The Leave codes of the catalogue (05-architecture.md §3.5). A rule checked again at approval
/// answers 409 there (LEAVE-63, the approval row of the state table), so it has a second entry with
/// the same code (ErrorCodeTests allows only that pair).
/// </summary>
public static class LeaveErrors
{
    public static readonly ErrorCode OutsideEmployment = ErrorCode.Rule(
        "leave.outside_employment",
        "A requested day is outside the person's employment."
    );

    public static readonly ErrorCode OutsideEmploymentAtApproval = ErrorCode.Conflict(
        "leave.outside_employment",
        "A requested day is after the person's end date."
    );

    public static readonly ErrorCode OutsideLeaveYears = ErrorCode.Rule(
        "leave.outside_leave_years",
        "Leave can be requested for this leave year and the next one only."
    );

    public static readonly ErrorCode OutsidePolicyValidity = ErrorCode.Rule(
        "leave.outside_policy_validity",
        "A requested day is outside the policy's validity."
    );

    public static readonly ErrorCode NotInPolicy = ErrorCode.Rule(
        "leave.not_in_policy",
        "This policy does not apply to you."
    );

    public static readonly ErrorCode NoWorkingDays = ErrorCode.Rule(
        "leave.no_working_days",
        "These dates contain no working day."
    );

    public static readonly ErrorCode InsufficientBalance = ErrorCode.Rule(
        "leave.insufficient_balance",
        "There is not enough leave balance for these dates."
    );

    public static readonly ErrorCode InsufficientBalanceAtApproval = ErrorCode.Conflict(
        "leave.insufficient_balance",
        "There is no longer enough leave balance for these dates."
    );

    public static readonly ErrorCode DaysHaveAttendance = ErrorCode.Rule(
        "leave.days_have_attendance",
        "Some of these days already have check-ins."
    );

    public static readonly ErrorCode DaysHaveAttendanceAtApproval = ErrorCode.Conflict(
        "leave.days_have_attendance",
        "Some of these days now have check-ins."
    );

    public static readonly ErrorCode LeaveOverlap = ErrorCode.Conflict(
        "leave.leave_overlap",
        "Some of these days are already requested."
    );

    public static readonly ErrorCode PolicyInUse = ErrorCode.Conflict(
        "leave.policy_in_use",
        "The type cannot change once the policy has requests or adjustments."
    );
}

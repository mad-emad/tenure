namespace Tenure.Api.Common.Activity;

/// <summary>
/// The verbs of the audit trail. An event's action is <c>&lt;entity&gt;.&lt;verb&gt;</c> in
/// lower-case kebab form, built from the entity's type and this verb (for example
/// <c>Employee</c> and <see cref="EmploymentEnded"/> give <c>employee.employment-ended</c>,
/// 02-rules/dashboard-and-activity.md ACT-01). This is the one enum of every module's verbs
/// (ACT-06); a missing verb is an integrator request.
/// </summary>
public enum ActivityAction
{
    // Every record: create, edit, delete (X-34), export (X-55) and import (PPL-57).
    Created,
    Updated,
    Deleted,
    Exported,
    Imported,

    // Identity (04-security.md).
    SignedIn,
    SignedOut,
    PasswordChanged,
    PasswordReset,
    InvitationIssued,
    InvitationAccepted,
    PasswordResetLinkIssued,

    // People: the lifecycle, access, account kind and compensation permission (PPL, COMP-25).
    Activated,
    InvitationCancelled,
    AccessSuspended,
    AccessRestored,
    EmploymentEnded,
    Reactivated,
    AccountKindChanged,
    CompensationPermissionGranted,
    CompensationPermissionRevoked,

    // Decisions on requests and their later steps (X-41, X-47, LEAVE, EXP, LOAN, DOC, EXIT).
    Approved,
    Rejected,
    Cancelled,
    Withdrawn,
    AutoApproved,
    Verified,
    Paid,
    PaidOut,
    Completed,

    // Attendance and shifts (ATT-08, ATT-41, ATT-42, SHF-22).
    CheckedIn,
    CheckedOut,
    FullDayMarked,
    ShiftChanged,

    // Leave balances (LEAVE-38).
    BalanceAdjusted,

    // Assets (AST-20 to AST-27).
    Assigned,
    Returned,
    StatusChanged,
    ConditionChanged,
    SentToMaintenance,
    BackFromMaintenance,
    Disposed,
    MarkedLost,

    // Hiring (HIRE).
    Released,
    Accepted,
    Declined,
    FeedbackRecorded,
    Hired,

    // Announcements (ANN).
    Liked,
    Unliked,
}

namespace Tenure.Api.Common.Activity;

/// <summary>
/// The actions of the audit trail. An event's action is <c>&lt;entity&gt;.&lt;verb&gt;</c> in
/// lower-case kebab form, built from the recorded entity's type and the member (for example
/// <c>Employee</c> and <see cref="EmploymentEnded"/> give <c>employee.employment-ended</c>,
/// 02-rules/dashboard-and-activity.md ACT-01). Where a rules chapter names the action
/// differently, its name is authoritative and the member carries it in
/// <see cref="ActionNameAttribute"/>; such a member gives that name whatever the entity.
/// This is the one enum of every module's actions (ACT-06); a missing one is an integrator
/// request. ActivityActionTests pins every name.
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

    /// <summary>The person accepted their invitation and activated their account (PPL-42).</summary>
    [ActionName("employee.activated")]
    InvitationAccepted,
    PasswordResetLinkIssued,

    // People: the lifecycle, access, account kind and compensation permission (PPL, COMP-25).
    // Activation is InvitationAccepted above.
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

    /// <summary>A resignation withdrawn while Waiting (EXIT-05, 09-demo.md SEED-62).</summary>
    [ActionName("resignation.withdrawn")]
    ResignationWithdrawn,

    /// <summary>A step taken by the system because no one else may decide it (X-47).</summary>
    [ActionName("approval.auto-approved")]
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

    // Compensation: a person's pay structure or salary components changed (ACT edge cases).
    [ActionName("compensation.updated")]
    CompensationUpdated,

    // Expenses: an expense request approved (ACT-01).
    [ActionName("expense.approved")]
    ExpenseApproved,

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

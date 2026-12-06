namespace Tenure.Api.Common.Activity;

/// <summary>
/// The verbs of the audit trail. An event's action is <c>&lt;entity&gt;.&lt;verb&gt;</c> in
/// lower-case kebab form, built from the entity's type and this verb (for example
/// <c>Employee</c> and <see cref="EmploymentEnded"/> give <c>employee.employment-ended</c>,
/// 02-rules/dashboard-and-activity.md ACT-01). The schema package adds the verbs of every module
/// (ACT-06); this is the one enum.
/// </summary>
public enum ActivityAction
{
    Created,
    Updated,
    Deleted,
    SignedIn,
    SignedOut,
    PasswordChanged,
    PasswordReset,
    InvitationIssued,
    InvitationAccepted,
    PasswordResetLinkIssued,
    EmploymentEnded,
    AutoApproved,
}

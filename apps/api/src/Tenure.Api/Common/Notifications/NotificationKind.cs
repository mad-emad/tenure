namespace Tenure.Api.Common.Notifications;

/// <summary>Every notification kind of 02-rules/notifications.md (NTF-10).</summary>
public enum NotificationKind
{
    LeaveSubmitted,
    LeaveDecided,
    LeaveCancelled,
    CorrectionSubmitted,
    CorrectionDecided,
    ShiftAssigned,
    ExpenseSubmitted,
    ExpenseDecided,
    ExpensePaid,
    LoanSubmitted,
    LoanDecided,
    LoanPaidOut,
    DocumentSubmitted,
    DocumentDecided,
    AssetAssigned,
    ExitSubmitted,
    ExitDecided,
    CandidateTaskAssigned,
    AnnouncementPosted,
    MentionedInAnnouncement,
    MentionedInComment,
    PraiseReceived,
}

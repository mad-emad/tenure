namespace Tenure.Api.Features.Praise;

/// <summary>
/// Pure rules for praise (02-rules/announcements-and-praise.md PRS-01 to PRS-07).
/// </summary>
public static class PraiseRules
{
    public const int DefaultPageSize = 10;

    /// <summary>Cannot praise yourself (PRS-01).</summary>
    public static bool IsSelf(Guid giverId, Guid recipientId) => giverId == recipientId;

    /// <summary>Only the giver or an Admin can remove a praise (PRS-04).</summary>
    public static bool CanDelete(Guid giverId, Guid callerId, bool callerIsAdmin) =>
        callerIsAdmin || giverId == callerId;
}

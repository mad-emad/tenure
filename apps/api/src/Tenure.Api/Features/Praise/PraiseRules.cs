using Tenure.Api.Features.Praise.Domain;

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

    /// <summary>The badge's label as the rules chapter names it (PRS-02).</summary>
    public static string BadgeLabel(PraiseBadge badge) =>
        badge switch
        {
            PraiseBadge.TopPerformer => "Top Performer",
            PraiseBadge.LeadershipImpact => "Leadership Impact",
            PraiseBadge.CustomerHero => "Customer Hero",
            PraiseBadge.AboveAndBeyond => "Above & Beyond",
            PraiseBadge.HighFive => "High Five",
            PraiseBadge.LeavingALegacy => "Leaving a Legacy",
            PraiseBadge.TeamPlayer => "Team Player",
            PraiseBadge.RockstarRookie => "Rockstar Rookie",
            PraiseBadge.RisingStar => "Rising Star",
            _ => throw new ArgumentOutOfRangeException(nameof(badge), badge, null),
        };

    /// <summary>
    /// What the audit trail shows and searches for a praise, which has no name of its own
    /// (ACT-07): "Team Player for Lina Haddad".
    /// </summary>
    public static string ActivityLabel(PraiseBadge badge, string recipientName) =>
        $"{BadgeLabel(badge)} for {recipientName}";
}

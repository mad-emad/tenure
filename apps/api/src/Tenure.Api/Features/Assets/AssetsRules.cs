using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets;

/// <summary>
/// Pure rules and calculations for Assets (02-rules/assets.md AST-02, AST-10, AST-21, AST-42).
/// </summary>
public static class AssetsRules
{
    public const int MaxPhotos = 5;
    public const int MaxBulkDelete = 500;
    public const int SampleKeyMaxLength = 200;

    /// <summary>
    /// Fixed icon set for asset types (AST-02, 03-data-model.md DM-92), stored by name; the web app
    /// maps each name to its icon.
    /// </summary>
    public static readonly IReadOnlySet<string> Icons = new HashSet<string>(
        [
            "laptop",
            "monitor",
            "smartphone",
            "tablet",
            "headphones",
            "hard-drive",
            "keyboard",
            "mouse",
            "printer",
            "server",
            "wifi",
            "armchair",
            "car",
            "key",
            "credit-card",
            "package",
            "wrench",
            "cpu",
        ],
        StringComparer.Ordinal
    );

    /// <summary>Tags are stored trimmed and upper-cased so the unique index matches (DM-25, X-82).</summary>
    public static string NormalizeTag(string tag) => tag.Trim().ToUpperInvariant();

    /// <summary>Checks purchase and warranty dates against the organization's today (AST-10).</summary>
    public static (string Field, string Message)? ValidateDates(
        DateOnly purchasedOn,
        DateOnly? warrantyExpiresOn,
        DateOnly today
    )
    {
        if (purchasedOn > today)
        {
            return ("purchasedOn", "Purchase date cannot be in the future.");
        }

        if (warrantyExpiresOn is { } warranty && warranty < purchasedOn)
        {
            return (
                "warrantyExpiresOn",
                "Warranty end date must be on or after the purchase date."
            );
        }

        return null;
    }

    /// <summary>An asset can be assigned to an Invited or Active employee, never an Ended one (AST-21).</summary>
    public static bool IsEligibleHolder(DateOnly? endDate, DateOnly today) =>
        endDate is null || endDate >= today;

    /// <summary>Whether an employee's employment has ended (AST-41, DM-41).</summary>
    public static bool HasEmploymentEnded(DateOnly? endDate, DateOnly today) =>
        endDate is not null && endDate < today;

    public sealed record ConditionCount(AssetCondition Condition, int Count);

    public sealed record Summary(
        int Total,
        int Available,
        int Assigned,
        int Unavailable,
        IReadOnlyList<ConditionCount> ByCondition
    );

    /// <summary>
    /// Server-side asset summary (AST-42): Total = non-Disposed; Available; Assigned;
    /// Unavailable = UnderMaintenance + Lost; condition counts over non-Disposed assets. Takes the
    /// number of assets per status and condition, so the database counts and only those groups
    /// are read.
    /// </summary>
    public static Summary Summarize(
        IEnumerable<(AssetStatus Status, AssetCondition Condition, int Count)> groups
    )
    {
        var nonDisposed = 0;
        var available = 0;
        var assigned = 0;
        var unavailable = 0;
        var byCondition = Enum.GetValues<AssetCondition>().ToDictionary(c => c, _ => 0);

        foreach (var (status, condition, count) in groups)
        {
            if (status == AssetStatus.Disposed)
            {
                continue;
            }

            nonDisposed += count;
            byCondition[condition] += count;
            switch (status)
            {
                case AssetStatus.Available:
                    available += count;
                    break;
                case AssetStatus.Assigned:
                    assigned += count;
                    break;
                case AssetStatus.UnderMaintenance:
                case AssetStatus.Lost:
                    unavailable += count;
                    break;
            }
        }

        return new Summary(
            nonDisposed,
            available,
            assigned,
            unavailable,
            [.. Enum.GetValues<AssetCondition>().Select(c => new ConditionCount(c, byCondition[c]))]
        );
    }
}

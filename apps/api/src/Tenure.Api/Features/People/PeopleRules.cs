using System.Globalization;
using System.Text.RegularExpressions;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People;

/// <summary>The People module's pure calculations and checks (05-architecture.md API-09).</summary>
public static partial class PeopleRules
{
    /// <summary>How far ahead a joining or end date may lie (PPL-30, PPL-80, PPL-85).</summary>
    public const int MaxDaysAhead = 365;

    public const int ImportedNumberMaxLength = 20;

    /// <summary>PPL-02: a personal email is 0–255 characters.</summary>
    public const int PersonalEmailMaxLength = 255;

    /// <summary>PPL-02: the earliest date of birth.</summary>
    public static readonly DateOnly EarliestDateOfBirth = new(1900, 1, 1);

    /// <summary>PPL-80: an end-of-employment note is 0–500 characters.</summary>
    public const int EndNoteMaxLength = 500;

    /// <summary>
    /// The distinct ids of the <c>@[id]</c> mention tokens in a text, in order of first
    /// appearance (X-83).
    /// </summary>
    public static IReadOnlyList<Guid> MentionedIds(string text) =>
        [
            .. MentionToken()
                .Matches(text)
                .Select(m => Guid.Parse(m.Groups["id"].Value, CultureInfo.InvariantCulture))
                .Distinct(),
        ];

    /// <summary>A demo roster number r as the employee number prefix + (1000 + r) (09-demo.md §5.2).</summary>
    public static string DemoNumber(string prefix, int rosterNumber) =>
        prefix + (1000 + rosterNumber).ToString(CultureInfo.InvariantCulture);

    /// <summary>A date of birth from 1900-01-01 to today (PPL-02).</summary>
    public static bool IsValidDateOfBirth(DateOnly? dateOfBirth, DateOnly today) =>
        dateOfBirth is not { } born || (born >= EarliestDateOfBirth && born <= today);

    /// <summary>The allowed characters of a phone number (PPL-02).</summary>
    public const string PhonePattern = @"^[0-9 +\-()]*$";

    /// <summary>Employee numbers are compared trimmed and upper-cased (PPL-10).</summary>
    /// <summary>
    /// An optional email address as a request holds it: cleaned (X-80), and null when empty, so
    /// <c>[EmailAddress]</c> checks only a value that was given (PPL-02, PPL-03).
    /// </summary>
    public static string? OptionalEmail(string? value) =>
        TextInput.Clean(value) is { Length: > 0 } email ? email : null;

    public static string NormalizeNumber(string number) => number.Trim().ToUpperInvariant();

    /// <summary>A number an import may bring: 1–20 letters, digits, <c>-</c> or <c>_</c> (PPL-53).</summary>
    public static bool IsImportableNumber(string number) => ImportableNumber().IsMatch(number);

    /// <summary>
    /// The employee-number counter after an import commits: the larger of the current counter and
    /// one more than the highest imported number made of the current prefix and digits only;
    /// numbers of any other form do not move it (PPL-13).
    /// </summary>
    public static int CounterAfterImport(int counter, string prefix, IEnumerable<string> numbers)
    {
        var normalizedPrefix = NormalizeNumber(prefix);
        var next = counter;
        foreach (var number in numbers.Select(NormalizeNumber))
        {
            if (
                number.Length > normalizedPrefix.Length
                && number.StartsWith(normalizedPrefix, StringComparison.Ordinal)
                && number[normalizedPrefix.Length..].All(char.IsAsciiDigit)
                && int.TryParse(
                    number[normalizedPrefix.Length..],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var value
                )
                && value < int.MaxValue
            )
            {
                next = Math.Max(next, value + 1);
            }
        }

        return next;
    }

    /// <summary>The derived lifecycle state (PPL lifecycle table, DM-41).</summary>
    public static LifecycleState StateOf(DateOnly? endDate, bool activated, DateOnly today) =>
        endDate is { } end && end < today ? LifecycleState.Ended
        : activated ? LifecycleState.Active
        : LifecycleState.Invited;

    /// <summary>
    /// An Admin who can act: an Admin account, activated, access not suspended, no end date
    /// recorded (PPL-49, the one definition).
    /// </summary>
    public static bool CanAct(bool isAdmin, bool activated, bool suspended, DateOnly? endDate) =>
        isAdmin && activated && !suspended && endDate is null;

    /// <summary>
    /// The reporting line would loop: walking up from the proposed manager reaches the person
    /// (ORG-31). The walk stops after as many steps as there are people, so a corrupt chain
    /// cannot loop forever.
    /// </summary>
    // Interim: moves to WP-10's Hierarchy.WouldCycle (Features/Organization/Domain) once it lands.
    internal static bool CreatesCycle(
        Guid personId,
        Guid proposedManagerId,
        IReadOnlyDictionary<Guid, Guid?> managerOf
    )
    {
        Guid? current = proposedManagerId;
        for (var steps = 0; current is { } id && steps <= managerOf.Count; steps++)
        {
            if (id == personId)
            {
                return true;
            }

            current = managerOf.GetValueOrDefault(id);
        }

        return false;
    }

    /// <summary>The invitation state an Admin sees for an Invited person (PPL-24).</summary>
    public static InvitationState InvitationStateOf(
        DateTimeOffset? latestOpenInvitationExpiresAt,
        DateTimeOffset now
    ) =>
        latestOpenInvitationExpiresAt is not { } expires ? InvitationState.NotInvited
        : expires > now ? InvitationState.Sent
        : InvitationState.Expired;

    /// <summary>
    /// An enum value from an import cell: the interface label or the member name, ignoring case,
    /// spaces, hyphens and underscores ("Full time", "full-time" and "FullTime" are the same,
    /// PPL-52).
    /// </summary>
    public static bool TryParseLabel<T>(string text, out T value)
        where T : struct, Enum
    {
        var key = Squash(text);
        foreach (var candidate in Enum.GetValues<T>())
        {
            if (string.Equals(Squash(candidate.ToString()), key, StringComparison.Ordinal))
            {
                value = candidate;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string Squash(string text) =>
        string.Concat(text.Where(char.IsLetterOrDigit)).ToUpperInvariant();

    [GeneratedRegex(
        "^[A-Za-z0-9_-]{1,20}$",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex ImportableNumber();

    [GeneratedRegex(
        @"@\[(?<id>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\]",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex MentionToken();
}

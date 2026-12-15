using System.Text.Json;
using Tenure.Api.Common.Contracts;

namespace Tenure.Api.Features.Activity;

public sealed record AuditChangeItem(string Field, string? From, string? To, bool Sensitive);

/// <summary>
/// A day of the sign-in window: its sign-ins, how many people were absent, and whether it was a
/// Holiday or a Weekend for most people.
/// </summary>
public sealed record SignInDayCount(DateOnly Date, int Count, int Absent, DayOff? DayOff);

public sealed record SignInActivityResponse(int Total, IReadOnlyList<SignInDayCount> Days);

/// <summary>
/// Pure rules for the audit trail and sign-in activity (02-rules/dashboard-and-activity.md
/// ACT-05, ACT-07, ACT-08, DASH-16; 04-security.md SEC-84).
/// </summary>
public static class ActivityRules
{
    public const int DefaultPageSize = 50;
    public const int SignInWindowDays = 7;

    public static readonly string[] CompensationActions =
    [
        "compensation.updated",
        "employee.compensation-permission-granted",
        "employee.compensation-permission-revoked",
    ];

    public static readonly string[] CompensationEntityTypes =
    [
        "SalaryComponent",
        "PayStructure",
        "PayStructureComponent",
    ];

    private static readonly HashSet<string> PayFieldNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "basicSalary",
        "basic salary",
        "paymentMethod",
        "payment method",
        "salaryComponent",
        "salary component",
        "componentAmount",
        "componentPercentage",
    };

    /// <summary>Whether an event belongs to compensation and requires compensation permission (ACT-07, SEC-84).</summary>
    public static bool IsCompensationEvent(string action, string entityType) =>
        CompensationActions.Contains(action, StringComparer.Ordinal)
        || CompensationEntityTypes.Contains(entityType, StringComparer.Ordinal);

    /// <summary>
    /// Parses the jsonb changes column of an audit event. Entries without <c>from</c> and <c>to</c>
    /// are sensitive fields recorded by name only (ACT-05).
    /// </summary>
    public static IReadOnlyList<AuditChangeItem> ParseChanges(
        string? json,
        bool includePayFields = true
    )
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var items = new List<AuditChangeItem>();
            foreach (var entry in doc.RootElement.EnumerateArray())
            {
                if (
                    entry.ValueKind != JsonValueKind.Object
                    || !entry.TryGetProperty("field", out var fieldEl)
                    || fieldEl.GetString() is not { Length: > 0 } field
                )
                {
                    continue;
                }

                if (!includePayFields && PayFieldNames.Contains(field))
                {
                    continue;
                }

                var hasFrom = entry.TryGetProperty("from", out var fromEl);
                var hasTo = entry.TryGetProperty("to", out var toEl);
                var sensitive = !hasFrom && !hasTo;
                items.Add(
                    new AuditChangeItem(
                        field,
                        hasFrom ? ReadValue(fromEl) : null,
                        hasTo ? ReadValue(toEl) : null,
                        sensitive
                    )
                );
            }

            return items;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>
    /// Counts sign-ins per organization-local calendar day over the 7-day window
    /// <c>today - 6 .. today</c> inclusive (DASH-16), beside each day's absences and whether it was a
    /// Holiday or a Weekend.
    /// </summary>
    public static SignInActivityResponse SummarizeSignIns(
        IEnumerable<DateTimeOffset> instants,
        DateOnly today,
        Func<DateTimeOffset, DateOnly> toLocalDate,
        IReadOnlyDictionary<DateOnly, OrgDay> attendance
    )
    {
        var firstDay = today.AddDays(-(SignInWindowDays - 1));
        var counts = new int[SignInWindowDays];

        foreach (var instant in instants)
        {
            var localDate = toLocalDate(instant);
            var offset = localDate.DayNumber - firstDay.DayNumber;
            if (offset is >= 0 and < SignInWindowDays)
            {
                counts[offset]++;
            }
        }

        var days = new SignInDayCount[SignInWindowDays];
        var total = 0;
        for (var i = 0; i < SignInWindowDays; i++)
        {
            var date = firstDay.AddDays(i);
            var day = attendance.GetValueOrDefault(date);
            days[i] = new SignInDayCount(date, counts[i], day?.Absent ?? 0, day?.DayOff);
            total += counts[i];
        }

        return new SignInActivityResponse(total, days);
    }

    private static string? ReadValue(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            JsonValueKind.String => element.GetString(),
            _ => element.GetRawText(),
        };
}

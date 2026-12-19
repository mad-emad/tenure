using System.Globalization;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Expenses;

/// <summary>
/// The pure rules of expenses (02-rules/expenses.md): amounts (X-12), custom field values (X-71),
/// the request total (EXP-13) and the summary (EXP-40 to EXP-44).
/// </summary>
public static class ExpensesRules
{
    /// <summary>The note of a step the system takes because nobody else may (X-47).</summary>
    public const string AutoApprovalNote = "Approved automatically: no other approver";

    public const decimal MaxAmount = 9_999_999_999.99m;

    public const int MaxItems = 50;
    public const int MaxFields = 20;
    public const int MaxReceipts = 5;
    public const int FieldValueMaxLength = 500;

    /// <summary>
    /// The category icons a person picks from (EXP-01, 03-data-model.md DM-86), stored by name; the
    /// web app maps each name to its icon. The interface chapter names no list, so the module
    /// keeps it.
    /// </summary>
    public static readonly IReadOnlySet<string> Icons = new HashSet<string>(
        [
            "receipt",
            "plane",
            "train",
            "car",
            "fuel",
            "bed",
            "utensils",
            "coffee",
            "laptop",
            "smartphone",
            "monitor",
            "wifi",
            "book-open",
            "graduation-cap",
            "briefcase",
            "package",
            "wrench",
            "gift",
        ],
        StringComparer.Ordinal
    );

    /// <summary>Why an amount is refused, or null (X-12): above 0, at most the limit, two decimals.</summary>
    public static string? AmountProblem(decimal amount)
    {
        if (amount <= 0)
        {
            return "The amount must be greater than 0.";
        }

        if (amount > MaxAmount)
        {
            return "The amount can be at most 9,999,999,999.99.";
        }

        return decimal.Round(amount, 2) != amount ? "Use at most two decimals." : null;
    }

    /// <summary>The request total: the sum of its item amounts, never rounded again (EXP-13, X-13).</summary>
    public static decimal Total(IEnumerable<decimal> amounts) => amounts.Sum();

    /// <summary>One field's definition, as loaded from the database (X-71).</summary>
    public sealed record FieldDefinition(
        Guid Id,
        string Name,
        CustomFieldType Type,
        bool IsMandatory
    );

    /// <summary>One value as sent: the field it is for and the text.</summary>
    public sealed record FieldInput(Guid? FieldId, string? Value);

    /// <summary>A refusal of one value, by its index in the input, or of the whole list (-1).</summary>
    public sealed record FieldProblem(int Index, string Member, string Message);

    /// <summary>
    /// Checks an item's values against its category's fields (X-71): every value is for a field
    /// of the category, at most once; a Number is a decimal with "." and no thousands separator;
    /// a Date is YYYY-MM-DD; a Text is at most 500 characters; a mandatory field is not empty. An
    /// empty optional value is dropped. Returns the values to store, by field, or the problems.
    /// </summary>
    public static (
        IReadOnlyDictionary<Guid, string> Values,
        IReadOnlyList<FieldProblem> Problems
    ) CheckFieldValues(IReadOnlyList<FieldDefinition> fields, IReadOnlyList<FieldInput> inputs)
    {
        var byId = fields.ToDictionary(f => f.Id);
        var values = new Dictionary<Guid, string>();
        var problems = new List<FieldProblem>();
        var seen = new HashSet<Guid>();
        for (var index = 0; index < inputs.Count; index++)
        {
            var input = inputs[index];
            if (input.FieldId is not { } fieldId || !byId.TryGetValue(fieldId, out var field))
            {
                problems.Add(new(index, "fieldId", "This field does not belong to the category."));
                continue;
            }

            if (!seen.Add(fieldId))
            {
                problems.Add(new(index, "fieldId", $"{field.Name} has more than one value."));
                continue;
            }

            var text = input.Value ?? "";
            if (text.Length == 0)
            {
                continue;
            }

            if (ValueProblem(field, text) is { } problem)
            {
                problems.Add(new(index, "value", problem));
                continue;
            }

            values[fieldId] = text;
        }

        foreach (var field in fields.Where(f => f.IsMandatory && !values.ContainsKey(f.Id)))
        {
            var index = IndexOf(inputs, field.Id);
            if (problems.All(p => p.Index != index || index < 0))
            {
                problems.Add(new(index, "value", $"{field.Name} is required."));
            }
        }

        return (values, problems);
    }

    /// <summary>Why a non-empty value does not fit its field's type, or null (X-71).</summary>
    public static string? ValueProblem(FieldDefinition field, string value) =>
        field.Type switch
        {
            _ when value.Length > FieldValueMaxLength =>
                $"{field.Name} can be at most {FieldValueMaxLength} characters.",
            CustomFieldType.Number when !IsPlainNumber(value) =>
                $"{field.Name} must be a number. Use . as the decimal separator.",
            CustomFieldType.Date
                when !DateOnly.TryParseExact(
                    value,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _
                ) => $"{field.Name} must be a date (YYYY-MM-DD).",
            _ => null,
        };

    // Digits with an optional sign and one "." between digits: no "," and no grouping (X-71).
    private static bool IsPlainNumber(string value)
    {
        var digits = value is ['-', .. var rest] ? rest : value;
        var parts = digits.Split('.');
        return parts.Length <= 2 && parts.All(p => p.Length > 0 && p.All(char.IsAsciiDigit));
    }

    private static int IndexOf(IReadOnlyList<FieldInput> inputs, Guid fieldId)
    {
        for (var i = 0; i < inputs.Count; i++)
        {
            if (inputs[i].FieldId == fieldId)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The summary's default range: the current calendar year (EXP-40, X-02).</summary>
    public static (DateOnly From, DateOnly To) DefaultRange(DateOnly today) =>
        (new DateOnly(today.Year, 1, 1), new DateOnly(today.Year, 12, 31));

    /// <summary>One request as the summary reads it: status, local dates and its items.</summary>
    public sealed record SummaryRequest(
        ExpenseRequestStatus Status,
        DateOnly SubmittedOn,
        DateOnly? PaidOn,
        IReadOnlyList<SummaryItem> Items
    )
    {
        public decimal Total => ExpensesRules.Total(Items.Select(i => i.Amount));
    }

    public sealed record SummaryItem(Guid CategoryId, decimal Amount);

    public sealed record CategoryAmount(Guid CategoryId, decimal Amount);

    public sealed record StatusCount(ExpenseRequestStatus Status, int Count);

    public sealed record MonthAmount(int Year, int Month, decimal Amount);

    public sealed record Summary(
        int PaidRequests,
        decimal PaidAmount,
        int WaitingRequests,
        IReadOnlyList<CategoryAmount> PaidByCategory,
        IReadOnlyList<StatusCount> RequestsByStatus,
        IReadOnlyList<MonthAmount> PaidPerMonth
    );

    /// <summary>
    /// The figures of the expense summary for a range, both ends included (EXP-40 to EXP-44, X-07):
    /// paid count and amount by paid date in the range; Waiting now, whatever the range; paid
    /// amount by item category, largest first; requests submitted in the range by current status;
    /// and the totals paid in each of the 12 months ending with the month of the range's end.
    /// </summary>
    public static Summary Summarize(
        IReadOnlyList<SummaryRequest> requests,
        DateOnly from,
        DateOnly to
    )
    {
        var paid = requests
            .Where(r =>
                r.Status == ExpenseRequestStatus.Paid
                && r.PaidOn is { } on
                && on >= from
                && on <= to
            )
            .ToList();
        var byCategory = paid.SelectMany(r => r.Items)
            .GroupBy(i => i.CategoryId)
            .Select(g => new CategoryAmount(g.Key, g.Sum(i => i.Amount)))
            .OrderByDescending(c => c.Amount)
            .ThenBy(c => c.CategoryId)
            .ToList();
        var byStatus = requests
            .Where(r => r.SubmittedOn >= from && r.SubmittedOn <= to)
            .GroupBy(r => r.Status)
            .OrderBy(g => g.Key)
            .Select(g => new StatusCount(g.Key, g.Count()))
            .ToList();
        var last = new DateOnly(to.Year, to.Month, 1);
        var months = Enumerable
            .Range(0, 12)
            .Select(back => last.AddMonths(back - 11))
            .Select(month => new MonthAmount(
                month.Year,
                month.Month,
                requests
                    .Where(r =>
                        r.Status == ExpenseRequestStatus.Paid
                        && r.PaidOn is { } on
                        && on.Year == month.Year
                        && on.Month == month.Month
                    )
                    .Sum(r => r.Total)
            ))
            .ToList();

        return new Summary(
            paid.Count,
            paid.Sum(r => r.Total),
            requests.Count(r => r.Status == ExpenseRequestStatus.Waiting),
            byCategory,
            byStatus,
            months
        );
    }

    /// <summary>The first month of the per-month window of <see cref="Summarize"/> (EXP-44).</summary>
    public static DateOnly FirstMonth(DateOnly to) =>
        new DateOnly(to.Year, to.Month, 1).AddMonths(-11);
}

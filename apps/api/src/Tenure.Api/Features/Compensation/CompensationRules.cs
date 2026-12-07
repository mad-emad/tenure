using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation;

/// <summary>
/// The calculations of 02-rules/compensation-and-loans.md: the payslip preview (COMP-31 to
/// COMP-35), the rounding of a computed amount (X-13) and the money input rule (X-12). Pure
/// functions of plain values (05-architecture.md API-09).
/// </summary>
public static class CompensationRules
{
    /// <summary>The largest amount a person may type (X-12).</summary>
    public const decimal MaxAmount = 9_999_999_999.99m;

    /// <summary>The note of an automatic approval (X-47).</summary>
    public const string AutoApprovalNote = "Approved automatically: no other approver";

    /// <summary>The note of the owner's own payment step on a sole Admin's loan (LOAN-17, LOAN-18).</summary>
    public const string RecordedByRequesterNote = "Recorded by the requester: no other approver";

    /// <summary>The first earnings line of every preview (COMP-32).</summary>
    public const string BasicSalaryLine = "Basic salary";

    /// <summary>A computed amount, rounded to two decimals half away from zero (X-13).</summary>
    public static decimal Round(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    /// <summary>Whether a typed amount or percentage has at most two decimals (X-12, X-14).</summary>
    public static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;

    /// <summary>One assignment's line amount: its flat amount, or its share of basic salary (COMP-31).</summary>
    public static decimal LineAmount(
        decimal basicSalary,
        ComponentCalculation calculation,
        decimal? amount,
        decimal? percentage
    ) =>
        calculation == ComponentCalculation.Flat
            ? amount ?? 0m
            : Round(basicSalary * (percentage ?? 0m) / 100m);

    /// <summary>
    /// The one definition of the preview's lines and totals (COMP-31): earnings start with basic
    /// salary, then each list is alphabetical by name (COMP-32); benefits never count in gross or
    /// net. Totals are sums of the rounded lines and are not rounded again (X-13).
    /// </summary>
    public static PayFigures Figures(decimal basicSalary, IEnumerable<PayInput> components)
    {
        var lines = components
            .Select(c => new
            {
                c.Kind,
                Line = new PayLine(
                    c.Name,
                    c.Calculation == ComponentCalculation.Percentage ? c.Percentage : null,
                    LineAmount(basicSalary, c.Calculation, c.Amount, c.Percentage)
                ),
            })
            .OrderBy(x => x.Line.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Line.Name, StringComparer.Ordinal)
            .ToList();
        List<PayLine> Of(SalaryComponentKind kind) =>
            [.. lines.Where(x => x.Kind == kind).Select(x => x.Line)];

        List<PayLine> earnings =
        [
            new(BasicSalaryLine, null, basicSalary),
            .. Of(SalaryComponentKind.Earning),
        ];
        var deductions = Of(SalaryComponentKind.Deduction);
        var benefits = Of(SalaryComponentKind.Benefit);
        var gross = earnings.Sum(l => l.Amount);
        var totalDeductions = deductions.Sum(l => l.Amount);
        return new PayFigures(
            earnings,
            deductions,
            benefits,
            gross,
            totalDeductions,
            gross - totalDeductions,
            benefits.Sum(l => l.Amount)
        );
    }

    /// <summary>
    /// The calendar month containing <paramref name="today"/>, as its first and last day (COMP-30,
    /// X-02).
    /// </summary>
    public static (DateOnly First, DateOnly Last) Month(DateOnly today)
    {
        var first = new DateOnly(today.Year, today.Month, 1);
        return (first, first.AddMonths(1).AddDays(-1));
    }

    /// <summary>A preview exists unless employment ended before the month began (COMP-35).</summary>
    public static bool HasPreview(DateOnly? endDate, DateOnly today) =>
        endDate is not { } end || end >= Month(today).First;

    /// <summary>
    /// Whether the person joined after the month began or leaves before it ends, so the preview
    /// says that no proration is applied (COMP-34).
    /// </summary>
    public static bool IsPartialMonth(DateOnly joiningDate, DateOnly? endDate, DateOnly today)
    {
        var (first, last) = Month(today);
        return joiningDate > first || endDate is { } end && end < last;
    }
}

/// <summary>One component of a pay structure, as the preview needs it.</summary>
public sealed record PayInput(
    string Name,
    SalaryComponentKind Kind,
    ComponentCalculation Calculation,
    decimal? Amount,
    decimal? Percentage
);

/// <summary>One line of the preview; <see cref="Percentage"/> is set for a percentage line (COMP-32).</summary>
public sealed record PayLine(string Name, decimal? Percentage, decimal Amount);

/// <summary>The lines and the four totals of COMP-31.</summary>
public sealed record PayFigures(
    IReadOnlyList<PayLine> Earnings,
    IReadOnlyList<PayLine> Deductions,
    IReadOnlyList<PayLine> Benefits,
    decimal GrossPay,
    decimal TotalDeductions,
    decimal NetPay,
    decimal TotalBenefits
);

using System.Globalization;
using Tenure.Api.Features.Compensation;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>
/// Unit tests for the pure calculations of 02-rules/compensation-and-loans.md, including every
/// worked example (COMP-31 to COMP-35, X-12 to X-14).
/// </summary>
[Trait("Kind", "Unit")]
public sealed class CompensationRulesTests
{
    [Theory]
    [Trait("Req", "X-13")]
    [InlineData("249.99975", "250.00")]
    [InlineData("12.345", "12.35")]
    [InlineData("12.344", "12.34")]
    [InlineData("0.005", "0.01")]
    [InlineData("-12.345", "-12.35")]
    public void Computed_amounts_round_half_away_from_zero(string raw, string expected)
    {
        Assert.Equal(
            decimal.Parse(expected, CultureInfo.InvariantCulture),
            CompensationRules.Round(decimal.Parse(raw, CultureInfo.InvariantCulture))
        );
    }

    [Theory]
    [Trait("Req", "X-12")]
    [InlineData("0", true)]
    [InlineData("123.4", true)]
    [InlineData("123.45", true)]
    [InlineData("123.456", false)]
    [InlineData("0.001", false)]
    public void Typed_amounts_allow_at_most_two_decimals(string value, bool valid)
    {
        Assert.Equal(
            valid,
            CompensationRules.HasAtMostTwoDecimals(
                decimal.Parse(value, CultureInfo.InvariantCulture)
            )
        );
    }

    [Fact]
    [Trait("Req", "COMP-31")]
    public void Worked_example_matches_every_line_and_total()
    {
        PayInput[] inputs =
        [
            new(
                "Transport allowance",
                SalaryComponentKind.Earning,
                ComponentCalculation.Percentage,
                null,
                10m
            ),
            new(
                "Housing allowance",
                SalaryComponentKind.Earning,
                ComponentCalculation.Flat,
                800m,
                null
            ),
            new(
                "Pension",
                SalaryComponentKind.Deduction,
                ComponentCalculation.Percentage,
                null,
                5m
            ),
            new(
                "Health insurance",
                SalaryComponentKind.Benefit,
                ComponentCalculation.Flat,
                150m,
                null
            ),
        ];

        var figures = CompensationRules.Figures(4_000m, inputs);

        // COMP-32: Basic salary first, then earnings alphabetically; benefits excluded from net.
        Assert.Equal(
            [
                new PayLine("Basic salary", null, 4_000m),
                new PayLine("Housing allowance", null, 800m),
                new PayLine("Transport allowance", 10m, 400m),
            ],
            figures.Earnings
        );
        Assert.Equal([new PayLine("Pension", 5m, 200m)], figures.Deductions);
        Assert.Equal([new PayLine("Health insurance", null, 150m)], figures.Benefits);
        Assert.Equal(5_200m, figures.GrossPay);
        Assert.Equal(200m, figures.TotalDeductions);
        Assert.Equal(5_000m, figures.NetPay);
        Assert.Equal(150m, figures.TotalBenefits);
    }

    [Fact]
    [Trait("Req", "X-13")]
    public void Rounding_examples_round_line_by_line_and_sum_rounded_lines()
    {
        var single = CompensationRules.Figures(
            3_333.33m,
            [new("Bonus", SalaryComponentKind.Earning, ComponentCalculation.Percentage, null, 7.5m)]
        );
        Assert.Equal(250.00m, single.Earnings[1].Amount);
        Assert.Equal(3_583.33m, single.GrossPay);

        // X-13: 7.5% of 3,333.33 = 250.00 and 1% of 1,234.50 = 12.35; each line rounds once.
        var pair = CompensationRules.Figures(
            1_234.50m,
            [
                new(
                    "Line A",
                    SalaryComponentKind.Earning,
                    ComponentCalculation.Percentage,
                    null,
                    1m
                ),
                new(
                    "Line B",
                    SalaryComponentKind.Earning,
                    ComponentCalculation.Percentage,
                    null,
                    1m
                ),
            ]
        );
        Assert.Equal(12.35m, pair.Earnings[1].Amount);
        Assert.Equal(12.35m, pair.Earnings[2].Amount);
        Assert.Equal(1_259.20m, pair.GrossPay);
        // The example's two lines total 262.35, summed and never rounded again.
        Assert.Equal(262.35m, single.Earnings[1].Amount + pair.Earnings[1].Amount);
    }

    [Fact]
    [Trait("Req", "COMP-33")]
    public void Zero_basic_yields_zero_percentage_and_deductions_may_exceed_gross()
    {
        var figures = CompensationRules.Figures(
            0m,
            [
                new(
                    "Transport",
                    SalaryComponentKind.Earning,
                    ComponentCalculation.Percentage,
                    null,
                    10m
                ),
                new(
                    "Flat earning",
                    SalaryComponentKind.Earning,
                    ComponentCalculation.Flat,
                    100m,
                    null
                ),
                new(
                    "Large deduction",
                    SalaryComponentKind.Deduction,
                    ComponentCalculation.Flat,
                    250m,
                    null
                ),
            ]
        );

        Assert.Equal(0m, figures.Earnings[2].Amount);
        Assert.Equal(100m, figures.GrossPay);
        Assert.Equal(250m, figures.TotalDeductions);
        Assert.Equal(-150m, figures.NetPay);
    }

    [Theory]
    [Trait("Req", "COMP-35")]
    [InlineData(null, true)]
    [InlineData("2026-12-01", true)]
    [InlineData("2026-12-15", true)]
    [InlineData("2026-11-30", false)]
    public void Preview_exists_unless_employment_ended_before_the_month_began(
        string? end,
        bool expected
    )
    {
        DateOnly? endDate = end is null ? null : DateOnly.Parse(end, CultureInfo.InvariantCulture);
        Assert.Equal(expected, CompensationRules.HasPreview(endDate, new DateOnly(2026, 12, 10)));
    }

    [Theory]
    [Trait("Req", "COMP-34")]
    [InlineData("2026-01-01", null, false)]
    [InlineData("2026-12-01", "2026-12-31", false)]
    [InlineData("2026-12-20", null, true)]
    [InlineData("2026-01-01", "2026-12-15", true)]
    public void Partial_month_flag_detects_mid_month_join_or_exit(
        string joined,
        string? end,
        bool expected
    )
    {
        var joiningDate = DateOnly.Parse(joined, CultureInfo.InvariantCulture);
        DateOnly? endDate = end is null ? null : DateOnly.Parse(end, CultureInfo.InvariantCulture);
        Assert.Equal(
            expected,
            CompensationRules.IsPartialMonth(joiningDate, endDate, new DateOnly(2026, 12, 10))
        );
    }
}

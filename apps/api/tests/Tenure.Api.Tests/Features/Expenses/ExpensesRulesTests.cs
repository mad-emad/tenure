using Tenure.Api.Features.Expenses;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Tests.Features.Expenses;

[Trait("Kind", "Unit")]
public sealed class ExpensesRulesTests
{
    [Theory]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("10.005", false)]
    [InlineData("10000000000", false)]
    [InlineData("0.01", true)]
    [InlineData("9999999999.99", true)]
    public void Amount_has_two_decimals_and_must_be_positive(string input, bool valid) =>
        Assert.Equal(
            valid,
            ExpensesRules.AmountProblem(
                decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture)
            )
                is null
        );

    [Theory]
    [InlineData(CustomFieldType.Number, "12,5", false)]
    [InlineData(CustomFieldType.Number, "-12.5", true)]
    [InlineData(CustomFieldType.Number, "12.5.1", false)]
    [InlineData(CustomFieldType.Date, "2026-02-29", false)]
    [InlineData(CustomFieldType.Date, "2028-02-29", true)]
    [InlineData(CustomFieldType.Text, "", false)]
    [InlineData(CustomFieldType.Text, "Conference", true)]
    public void Custom_fields_enforce_type_and_required_state(
        CustomFieldType type,
        string value,
        bool valid
    )
    {
        var id = Guid.NewGuid();
        var (values, problems) = ExpensesRules.CheckFieldValues(
            [new(id, "Reference", type, true)],
            [new(id, value)]
        );
        Assert.Equal(valid, problems.Count == 0);
        Assert.Equal(valid, values.ContainsKey(id));
    }

    [Fact]
    public void Worked_summary_uses_payment_date_submitted_date_and_item_category()
    {
        var travel = Guid.NewGuid();
        var meals = Guid.NewGuid();
        var (from, to) = ExpensesRules.DefaultRange(new(2026, 4, 2));
        var totals = ExpensesRules.Summarize(
            [
                new(
                    ExpenseRequestStatus.Paid,
                    from,
                    new(2026, 3, 10),
                    [new(travel, 300m), new(meals, 45.50m)]
                ),
                new(ExpenseRequestStatus.Paid, from, new(2026, 4, 2), [new(travel, 120m)]),
                new(ExpenseRequestStatus.Approved, from, null, [new(travel, 80m)]),
                new(ExpenseRequestStatus.Waiting, from, null, [new(meals, 60m)]),
                new(ExpenseRequestStatus.Waiting, from.AddDays(-1), null, []),
            ],
            from,
            to
        );
        Assert.Equal(
            (2, 465.50m, 2),
            (totals.PaidRequests, totals.PaidAmount, totals.WaitingRequests)
        );
        Assert.Equal([new(travel, 420m), new(meals, 45.50m)], totals.PaidByCategory);
        Assert.Equal(
            1,
            Assert
                .Single(totals.RequestsByStatus, row => row.Status == ExpenseRequestStatus.Waiting)
                .Count
        );
        Assert.Equal(
            2,
            Assert
                .Single(totals.RequestsByStatus, row => row.Status == ExpenseRequestStatus.Paid)
                .Count
        );
        Assert.Equal(
            [0m, 0m, 345.50m, 120m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m],
            totals.PaidPerMonth.Select(row => row.Amount)
        );
    }
}

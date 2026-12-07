using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseSummary;

/// <summary>
/// <c>GET /api/v1/expense-summary</c>: the Admin's expense figures for a date range, by default
/// the current calendar year, computed on the server (02-rules/expenses.md EXP-40 to EXP-45). The
/// amounts are in the organization's currency, which the session carries.
/// </summary>
public static class GetExpenseSummary
{
    public sealed record CategoryAmount(
        Guid CategoryId,
        string Name,
        string Icon,
        TagColor Color,
        decimal Amount
    );

    public sealed record StatusCount(ExpenseRequestStatus Status, int Count);

    public sealed record MonthAmount(int Year, int Month, decimal Amount);

    public sealed record Response(
        DateOnly From,
        DateOnly To,
        int PaidRequests,
        decimal PaidAmount,
        int WaitingRequests,
        IReadOnlyList<CategoryAmount> PaidByCategory,
        IReadOnlyList<StatusCount> RequestsByStatus,
        IReadOnlyList<MonthAmount> PaidPerMonth
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetExpenseSummary))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        DateOnly? from,
        DateOnly? to,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var (defaultFrom, defaultTo) = ExpensesRules.DefaultRange(clock.Today);
        var start = from ?? defaultFrom;
        var end = to ?? defaultTo;
        if (start > end)
        {
            throw new InvalidRequestException("to", "The end date is before the start date.");
        }

        var rows = await LoadSummaryRequestsAsync(db, clock, start, end, ct);
        var summary = ExpensesRules.Summarize(rows, start, end);
        return TypedResults.Ok(await ToResponseAsync(db, start, end, summary, ct));
    }

    private static async Task<List<ExpensesRules.SummaryRequest>> LoadSummaryRequestsAsync(
        AppDbContext db,
        OrgClock clock,
        DateOnly start,
        DateOnly end,
        CancellationToken ct
    )
    {
        var submittedFrom = clock.ToInstant(start, TimeOnly.MinValue);
        var until = clock.ToInstant(end.AddDays(1), TimeOnly.MinValue);
        var firstMonth = ExpensesRules.FirstMonth(end);
        var paidFrom = clock.ToInstant(start < firstMonth ? start : firstMonth, TimeOnly.MinValue);
        var monthsUntil = clock.ToInstant(
            new DateOnly(end.Year, end.Month, 1).AddMonths(1),
            TimeOnly.MinValue
        );
        var paidUntil = monthsUntil > until ? monthsUntil : until;
        var requests = await db.Set<ExpenseRequest>()
            .AsNoTracking()
            .Where(r =>
                r.Status == ExpenseRequestStatus.Waiting
                || (r.CreatedAt >= submittedFrom && r.CreatedAt < until)
                || (r.PaidAt != null && r.PaidAt >= paidFrom && r.PaidAt < paidUntil)
            )
            .Select(r => new
            {
                r.Id,
                r.Status,
                r.CreatedAt,
                r.PaidAt,
            })
            .ToListAsync(ct);
        var ids = requests.Select(r => r.Id).ToList();
        var items = (
            await db.Set<ExpenseItem>()
                .AsNoTracking()
                .Where(i => ids.Contains(i.ExpenseRequestId))
                .Select(i => new
                {
                    i.ExpenseRequestId,
                    i.ExpenseCategoryId,
                    i.Amount,
                })
                .ToListAsync(ct)
        ).ToLookup(i => i.ExpenseRequestId);

        return
        [
            .. requests.Select(r => new ExpensesRules.SummaryRequest(
                r.Status,
                clock.ToLocalDate(r.CreatedAt),
                r.PaidAt is { } paidAt ? clock.ToLocalDate(paidAt) : null,
                [
                    .. items[r.Id]
                        .Select(i => new ExpensesRules.SummaryItem(i.ExpenseCategoryId, i.Amount)),
                ]
            )),
        ];
    }

    private static async Task<Response> ToResponseAsync(
        AppDbContext db,
        DateOnly start,
        DateOnly end,
        ExpensesRules.Summary summary,
        CancellationToken ct
    )
    {
        var categoryIds = summary.PaidByCategory.Select(c => c.CategoryId).ToList();
        var categories = await db.Set<ExpenseCategory>()
            .AsNoTracking()
            .Where(c => categoryIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, ct);
        return new Response(
            start,
            end,
            summary.PaidRequests,
            summary.PaidAmount,
            summary.WaitingRequests,
            [
                .. summary.PaidByCategory.Select(c => new CategoryAmount(
                    c.CategoryId,
                    categories[c.CategoryId].Name,
                    categories[c.CategoryId].Icon,
                    categories[c.CategoryId].Color,
                    c.Amount
                )),
            ],
            [
                .. Enum.GetValues<ExpenseRequestStatus>()
                    .Select(s => new StatusCount(
                        s,
                        summary.RequestsByStatus.FirstOrDefault(c => c.Status == s)?.Count ?? 0
                    )),
            ],
            [.. summary.PaidPerMonth.Select(m => new MonthAmount(m.Year, m.Month, m.Amount))]
        );
    }
}

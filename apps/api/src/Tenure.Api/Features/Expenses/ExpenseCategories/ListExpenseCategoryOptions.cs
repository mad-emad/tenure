using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseCategories;

/// <summary>
/// <c>GET /api/v1/expense-categories/options</c>: every category with its field definitions,
/// unpaged and sorted by title, for anyone signed in to fill in a request and to filter lists
/// (02-rules/expenses.md EXP-03, 05-architecture.md API-59).
/// </summary>
public static class ListExpenseCategoryOptions
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListExpenseCategoryOptions))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<List<ExpenseCategoryResponse>>> Handle(
        AppDbContext db,
        CancellationToken ct
    )
    {
        var categories = await db.Set<ExpenseCategory>()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .ToListAsync(ct);
        var fields = await ExpenseCategoryResponse.FieldsAsync(
            db,
            [.. categories.Select(c => c.Id)],
            ct
        );

        return TypedResults.Ok(
            categories
                .Select(c => new ExpenseCategoryResponse(
                    c.Id,
                    c.Name,
                    c.Description,
                    c.Icon,
                    c.Color,
                    fields.GetValueOrDefault(c.Id, [])
                ))
                .ToList()
        );
    }
}

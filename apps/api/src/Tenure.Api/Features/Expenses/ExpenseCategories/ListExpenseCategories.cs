using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseCategories;

/// <summary>
/// <c>GET /api/v1/expense-categories</c>: the paged category list for Admins, searched on the
/// title, with the number of fields and of items that use each (02-rules/expenses.md EXP-03).
/// </summary>
public static class ListExpenseCategories
{
    public sealed record Item(
        Guid Id,
        string Name,
        string Description,
        string Icon,
        TagColor Color,
        int FieldCount,
        int ItemCount
    );

    private static readonly SortKeys<ExpenseCategory> Sorts = new("name")
    {
        ["name"] = c => c.Name,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListExpenseCategories))
            .WithDescription("`q` searches the category title.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var page = await db.Set<ExpenseCategory>()
            .AsNoTracking()
            .WhereSearch(paging.Q, c => c.Name)
            .SortBy(paging.Sort, Sorts)
            .Select(c => new Item(
                c.Id,
                c.Name,
                c.Description,
                c.Icon,
                c.Color,
                db.Set<ExpenseCategoryField>().Count(f => f.ExpenseCategoryId == c.Id),
                db.Set<ExpenseItem>().Count(i => i.ExpenseCategoryId == c.Id)
            ))
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(page);
    }
}

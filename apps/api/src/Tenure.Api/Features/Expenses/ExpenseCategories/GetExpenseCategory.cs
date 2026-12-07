using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseCategories;

/// <summary>
/// <c>GET /api/v1/expense-categories/{id}</c>: one category with its fields, for anyone signed in
/// (02-rules/expenses.md EXP-03).
/// </summary>
public static class GetExpenseCategory
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetExpenseCategory))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<ExpenseCategoryResponse>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var category = await db.RequireAsync<ExpenseCategory>(id, ct);
        return TypedResults.Ok(await ExpenseCategoryResponse.LoadAsync(db, category, ct));
    }
}

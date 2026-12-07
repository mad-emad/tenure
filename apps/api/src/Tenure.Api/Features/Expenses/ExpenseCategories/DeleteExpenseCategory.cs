using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseCategories;

/// <summary>
/// <c>DELETE /api/v1/expense-categories/{id}</c>: an Admin deletes a category no item uses; its
/// fields go with it. While items use it the delete is refused with their count
/// (02-rules/expenses.md EXP-04, X-32).
/// </summary>
public static class DeleteExpenseCategory
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteExpenseCategory))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var category = await db.RequireAsync<ExpenseCategory>(id, ct);
        var references = EntityReferences.Of(
            (
                "ExpenseItem",
                await db.Set<ExpenseItem>().CountAsync(i => i.ExpenseCategoryId == id, ct)
            )
        );
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        db.Remove(category);
        activity.Record(ActivityAction.Deleted, category);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

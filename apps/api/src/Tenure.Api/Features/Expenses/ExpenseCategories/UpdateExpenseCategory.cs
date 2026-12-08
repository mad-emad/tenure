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
/// <c>PUT /api/v1/expense-categories/{id}</c>: an Admin edits a category and its whole field list.
/// A field with values keeps its type and cannot be removed; renaming, reordering and the
/// mandatory flag are always allowed and never invalidate stored items (02-rules/expenses.md
/// EXP-02, X-72).
/// </summary>
public static class UpdateExpenseCategory
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateExpenseCategory))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<ExpenseCategoryResponse>> Handle(
        Guid id,
        ExpenseCategoryRequest request,
        AppDbContext db,
        IActivityLog activity,
        RowLocks locks,
        CancellationToken ct
    )
    {
        request.Validate();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<ExpenseCategory>(id, ct);
        var category = await db.RequireAsync<ExpenseCategory>(id, ct);
        var name = request.Name;
        if (await db.Set<ExpenseCategory>().AnyAsync(c => c.Id != id && c.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var changes = await request.ApplyAsync(db, category, isNew: false, ct);
        if (changes.Count > 0)
        {
            activity.Record(ActivityAction.Updated, category, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return TypedResults.Ok(await ExpenseCategoryResponse.LoadAsync(db, category, ct));
    }
}

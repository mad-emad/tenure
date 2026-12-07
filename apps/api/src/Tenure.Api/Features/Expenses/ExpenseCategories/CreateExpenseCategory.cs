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
/// <c>POST /api/v1/expense-categories</c>: an Admin adds a category with its custom fields; the
/// title is unique in the organization, ignoring case (02-rules/expenses.md EXP-01 to EXP-03, X-82).
/// </summary>
public static class CreateExpenseCategory
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateExpenseCategory))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<ExpenseCategoryResponse>> Handle(
        ExpenseCategoryRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        request.Validate();
        var name = request.Name;
        if (await db.Set<ExpenseCategory>().AnyAsync(c => c.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var category = new ExpenseCategory(name, request.Description ?? "");
        db.Add(category);
        await request.ApplyAsync(db, category, isNew: true, ct);
        activity.Record(ActivityAction.Created, category);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/expense-categories/{category.Id}",
            await ExpenseCategoryResponse.LoadAsync(db, category, ct)
        );
    }
}

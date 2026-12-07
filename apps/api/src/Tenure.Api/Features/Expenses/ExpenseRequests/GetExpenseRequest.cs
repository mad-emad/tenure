using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>GET /api/v1/expense-requests/{id}</c>: one request, for its owner, their manager or an
/// Admin (02-rules/expenses.md EXP-30 to EXP-32, 04-security.md matrix "Read a claim").
/// </summary>
public static class GetExpenseRequest
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetExpenseRequest))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<ExpenseRequestResponse>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var expense = await db.RequireAsync<ExpenseRequest>(id, ct);
        if (
            !access.IsSelf(expense.EmployeeId)
            && !access.IsAdmin
            && !await access.IsManagerOfAsync(expense.EmployeeId, ct)
        )
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        return TypedResults.Ok(
            await ExpenseRequestResponse.LoadAsync(db, access, clock, expense, ct)
        );
    }
}

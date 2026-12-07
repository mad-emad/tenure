using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>GET /api/v1/me/expense-requests</c>: the caller's own requests in every status, with the
/// filters and sorts of EXP-33 (02-rules/expenses.md EXP-30).
/// </summary>
public static class ListMyExpenseRequests
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListMyExpenseRequests))
            .WithDescription(ExpenseRequestList.MineDescription)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<ExpenseRequestList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        [AsParameters] ExpenseRequestList.Filters filters,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<ExpenseRequest>(), ListScope.Me, r => r.EmployeeId);
        return TypedResults.Ok(
            await ExpenseRequestList.PageAsync(
                db,
                access,
                scoped,
                filters,
                employeeId: null,
                searchNames: false,
                paging,
                clock,
                ct
            )
        );
    }
}

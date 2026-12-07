using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>GET /api/v1/expense-requests</c>: every request of the organization, for Admins; "Approved,
/// awaiting payment" is the <c>approved</c> status (02-rules/expenses.md EXP-32, EXP-33).
/// </summary>
public static class ListExpenseRequests
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListExpenseRequests))
            .WithDescription(ExpenseRequestList.Description)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<ExpenseRequestList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        [AsParameters] ExpenseRequestList.Filters filters,
        Guid? employeeId,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<ExpenseRequest>(), ListScope.Everyone, r => r.EmployeeId);
        return TypedResults.Ok(
            await ExpenseRequestList.PageAsync(
                db,
                access,
                scoped,
                filters,
                employeeId,
                searchNames: true,
                paging,
                clock,
                ct
            )
        );
    }
}

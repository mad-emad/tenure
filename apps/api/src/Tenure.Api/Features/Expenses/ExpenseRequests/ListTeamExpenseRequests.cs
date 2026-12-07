using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// <c>GET /api/v1/team/expense-requests</c>: the requests of the caller's direct reports in every
/// status, never their reports' reports (02-rules/expenses.md EXP-31, EXP-33).
/// </summary>
public static class ListTeamExpenseRequests
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListTeamExpenseRequests))
            .WithDescription(ExpenseRequestList.Description)
            .RequireAuthorization(Policies.HasDirectReports);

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
        var scoped = access.Scope(db.Set<ExpenseRequest>(), ListScope.Team, r => r.EmployeeId);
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

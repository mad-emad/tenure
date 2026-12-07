using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>GET /api/v1/loans</c>: every loan of the organization, for Admins (LOAN-20, LOAN-21),
/// filterable by status, loan type and person.
/// </summary>
public static class ListLoans
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListLoans))
            .WithDescription(LoanList.Description)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<LoanList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        LoanStatus? status,
        Guid? loanTypeId,
        Guid? employeeId,
        AppDbContext db,
        Access access,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<Loan>(), ListScope.Everyone, l => l.EmployeeId);
        return TypedResults.Ok(
            await LoanList.PageAsync(
                db,
                access,
                scoped,
                new LoanList.Filters(status, loanTypeId, employeeId),
                paging,
                ct
            )
        );
    }
}

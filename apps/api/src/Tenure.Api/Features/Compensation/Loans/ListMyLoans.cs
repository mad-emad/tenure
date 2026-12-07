using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary><c>GET /api/v1/me/loans</c>: the caller's own loans (LOAN-20), filterable by status and loan type.</summary>
public static class ListMyLoans
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListMyLoans))
            .WithDescription(LoanList.Description)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<LoanList.Item>>> Handle(
        [AsParameters] PagedRequest paging,
        LoanStatus? status,
        Guid? loanTypeId,
        AppDbContext db,
        Access access,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<Loan>(), ListScope.Me, l => l.EmployeeId);
        return TypedResults.Ok(
            await LoanList.PageAsync(
                db,
                access,
                scoped,
                new LoanList.Filters(status, loanTypeId, null),
                paging,
                ct
            )
        );
    }
}

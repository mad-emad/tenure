using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.LoanTypes;

/// <summary><c>GET /api/v1/loan-types</c>: every loan type, active or not, for Admins (LOAN-01).</summary>
public static class ListLoanTypes
{
    private static readonly SortKeys<LoanType> Sorts = new("name")
    {
        ["name"] = t => t.Name,
        ["isActive"] = t => t.IsActive,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListLoanTypes))
            .WithDescription("`q` searches the loan type name. Sort by `name` or `isActive`.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<LoanTypeResponse>>> Handle(
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        CancellationToken ct
    ) =>
        TypedResults.Ok(
            await db.Set<LoanType>()
                .AsNoTracking()
                .WhereSearch(paging.Q, t => t.Name)
                .SortBy(paging.Sort, Sorts)
                .Select(t => new LoanTypeResponse(
                    t.Id,
                    t.Name,
                    t.Description,
                    t.IsActive,
                    db.Set<Loan>().Count(l => l.LoanTypeId == t.Id)
                ))
                .ToPagedResponseAsync(paging, ct)
        );
}

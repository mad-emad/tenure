using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>GET /api/v1/loans/{id}</c>: one loan, for its owner or an Admin; a manager of the person does
/// not see it (LOAN-20).
/// </summary>
public static class GetLoan
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetLoan))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<LoanResponse>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        CancellationToken ct
    )
    {
        var loan = await db.Set<Loan>().AsNoTracking().SingleOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        if (!access.IsSelf(loan.EmployeeId) && !access.IsAdmin)
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        return TypedResults.Ok(await LoanResponse.LoadAsync(db, access, loan, ct));
    }
}

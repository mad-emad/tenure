using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>POST /api/v1/loans/{id}/withdraw</c>: the owner removes their Waiting loan; it is deleted and
/// the audit event records it (LOAN-11, X-41).
/// </summary>
public static class WithdrawLoan
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/withdraw", Handle)
            .WithName(nameof(WithdrawLoan))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var loan = await LoanChecks.RequireOwnAsync(db, access, id, ct);
        if (loan.Status != LoanStatus.Waiting)
        {
            throw DomainException.StateChanged(loan.Status);
        }

        db.Remove(loan);
        activity.Record(ActivityAction.Withdrawn, loan);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

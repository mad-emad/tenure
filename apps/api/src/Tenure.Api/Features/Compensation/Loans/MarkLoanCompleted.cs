using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>POST /api/v1/loans/{id}/mark-completed</c>: an Admin other than the owner records that a Paid
/// out loan was fully repaid today; final (LOAN-18, X-43). The sole Admin records it on their own
/// automatically approved loan. No notification is sent (LOAN-22).
/// </summary>
public static class MarkLoanCompleted
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/mark-completed", Handle)
            .WithName(nameof(MarkLoanCompleted))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<LoanResponse>> Handle(
        Guid id,
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var (loan, ownerAlone) = await LoanPayments.RequireAsync(db, access, id, ct);
        loan.MarkCompleted(user.EmployeeId, clock.Today, ownerAlone);
        LoanPayments.Record(
            activity,
            ActivityAction.Completed,
            loan,
            loan.IsRecordedByOwner(user.EmployeeId)
        );
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(await LoanResponse.LoadAsync(db, access, loan, ct));
    }
}

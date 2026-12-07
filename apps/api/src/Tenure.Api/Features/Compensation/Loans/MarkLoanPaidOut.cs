using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>POST /api/v1/loans/{id}/mark-paid-out</c>: an Admin other than the owner records that an
/// Approved loan was paid out today; the owner is notified (LOAN-17, LOAN-22, X-43). The sole
/// Admin records it on their own automatically approved loan.
/// </summary>
public static class MarkLoanPaidOut
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/mark-paid-out", Handle)
            .WithName(nameof(MarkLoanPaidOut))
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
        INotifier notifier,
        CancellationToken ct
    )
    {
        var (loan, ownerAlone) = await LoanPayments.RequireAsync(db, access, id, ct);
        loan.MarkPaidOut(user.EmployeeId, clock.Today, ownerAlone);
        LoanPayments.Record(
            activity,
            ActivityAction.PaidOut,
            loan,
            loan.IsRecordedByOwner(user.EmployeeId)
        );
        notifier.Notify(loan.EmployeeId, NotificationKind.LoanPaidOut, LoanApproval.Target(loan));
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(await LoanResponse.LoadAsync(db, access, loan, ct));
    }
}

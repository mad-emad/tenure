using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>POST /api/v1/me/loans</c>: the caller asks for a loan for themselves; it is Waiting and every
/// eligible Admin is notified, or it is approved at once when no Admin other than the caller may
/// decide it (LOAN-10, LOAN-13, LOAN-22, X-47).
/// </summary>
public static class RequestLoan
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(RequestLoan))
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<LoanResponse>> Handle(
        LoanRequest request,
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        var type = await request.ValidateAsync(db, ct);
        var loan = new Loan(user.EmployeeId, type.Id, request.Amount!.Value, request.Reason);
        db.Add(loan);
        activity.Record(ActivityAction.Created, loan);
        await LoanApproval.RouteAsync(access, clock, activity, notifier, loan, ct);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/loans/{loan.Id}",
            await LoanResponse.LoadAsync(db, access, loan, ct)
        );
    }
}

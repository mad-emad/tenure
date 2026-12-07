using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>POST /api/v1/loans/{id}/approve</c>: an Admin other than the owner approves a Waiting loan,
/// with an optional note; the owner is notified (LOAN-12, LOAN-15, LOAN-22). A conditional update
/// on Waiting (X-43).
/// </summary>
public static class ApproveLoan
{
    public sealed record Request
    {
        [StringLength(Loan.DecisionNoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/approve", Handle)
            .WithName(nameof(ApproveLoan))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<LoanResponse>> Handle(
        Guid id,
        Request? request,
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        var loan = await LoanChecks.RequireDecidableAsync(
            db,
            access,
            LoanApproval.Decision,
            id,
            ct
        );
        loan.Approve(user.EmployeeId, clock.Now, request?.Note);
        activity.Record(ActivityAction.Approved, loan, request?.Note);
        notifier.Notify(
            loan.EmployeeId,
            NotificationKind.LoanDecided,
            LoanApproval.DecidedTarget(loan)
        );
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(await LoanResponse.LoadAsync(db, access, loan, ct));
    }
}

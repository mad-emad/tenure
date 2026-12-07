using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>POST /api/v1/loans/{id}/reject</c>: an Admin other than the owner rejects a Waiting loan with
/// a reason; final (LOAN-16, LOAN-22, X-43).
/// </summary>
public static class RejectLoan
{
    // The reason is required, but its absence is reported after the own-request check, so the
    // owner gets 403 rather than 400 (AUTHZ-05).
    public sealed record Request
    {
        [StringLength(Loan.DecisionNoteMaxLength)]
        public string? Reason
        {
            get;
            init => field = value is null ? null : TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/reject", Handle)
            .WithName(nameof(RejectLoan))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<LoanResponse>> Handle(
        Guid id,
        Request request,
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
        if (string.IsNullOrEmpty(request.Reason))
        {
            throw new InvalidRequestException("reason", "A rejection needs a reason.");
        }

        loan.Reject(user.EmployeeId, clock.Now, request.Reason);
        activity.Record(ActivityAction.Rejected, loan, request.Reason);
        notifier.Notify(
            loan.EmployeeId,
            NotificationKind.LoanDecided,
            LoanApproval.DecidedTarget(loan)
        );
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(await LoanResponse.LoadAsync(db, access, loan, ct));
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>PUT /api/v1/loans/{id}</c>: the owner changes the type, amount and reason of their loan while
/// it is Waiting; once it has left Waiting they are fixed for good (LOAN-11). No status changes
/// here (LOAN-14).
/// </summary>
public static class UpdateLoan
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateLoan))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<LoanResponse>> Handle(
        Guid id,
        LoanRequest request,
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

        var type = await request.ValidateAsync(db, ct);
        var amount = request.Amount!.Value;
        List<FieldChange> changes = [];
        if (type.Id != loan.LoanTypeId)
        {
            var before = await db.Set<LoanType>()
                .Where(t => t.Id == loan.LoanTypeId)
                .Select(t => t.Name)
                .SingleAsync(ct);
            changes.Add(new FieldChange("loanType", before, type.Name));
        }

        // A loan's amount is listed without values (ACT-05).
        if (amount != loan.Amount)
        {
            changes.Add(new FieldChange("amount", null, null, true));
        }

        if (!string.Equals(request.Reason, loan.Reason, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("reason", loan.Reason, request.Reason));
        }

        if (changes.Count > 0)
        {
            loan.Edit(type.Id, amount, request.Reason);
            activity.Record(ActivityAction.Updated, loan, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(await LoanResponse.LoadAsync(db, access, loan, ct));
    }
}

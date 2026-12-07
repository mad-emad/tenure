using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.LoanTypes;

/// <summary>
/// <c>DELETE /api/v1/loan-types/{id}</c>: an Admin deletes a loan type no loan refers to (LOAN-03,
/// X-32); the event keeps its name (X-34).
/// </summary>
public static class DeleteLoanType
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteLoanType))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var type = await db.RequireAsync<LoanType>(id, ct);
        var references = EntityReferences.Of(
            ("Loan", await db.Set<Loan>().CountAsync(l => l.LoanTypeId == id, ct))
        );
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        db.Remove(type);
        activity.Record(ActivityAction.Deleted, type);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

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
/// <c>POST /api/v1/loan-types</c>: an Admin adds a loan type whose name is not yet used, ignoring
/// letter case (LOAN-01, X-82).
/// </summary>
public static class CreateLoanType
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateLoanType))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<LoanTypeResponse>> Handle(
        LoanTypeRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var name = request.Name;
        if (await db.Set<LoanType>().AnyAsync(t => t.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var type = new LoanType(name, request.Description ?? "");
        if (request.IsActive == false)
        {
            type.Change(type.Name, type.Description, false);
        }

        db.Add(type);
        activity.Record(ActivityAction.Created, type);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/loan-types/{type.Id}",
            await LoanTypeResponse.LoadAsync(db, type, ct)
        );
    }
}

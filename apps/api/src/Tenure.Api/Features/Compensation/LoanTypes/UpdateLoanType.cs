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
/// <c>PUT /api/v1/loan-types/{id}</c>: an Admin renames, describes or switches a loan type on or
/// off; existing loans are not affected (LOAN-01, LOAN-02).
/// </summary>
public static class UpdateLoanType
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateLoanType))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<LoanTypeResponse>> Handle(
        Guid id,
        LoanTypeRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var type = await db.RequireAsync<LoanType>(id, ct);
        var name = request.Name;
        var description = request.Description ?? "";
        var isActive = request.IsActive ?? true;
        if (await db.Set<LoanType>().AnyAsync(t => t.Id != id && t.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        List<FieldChange> changes = [];
        if (!string.Equals(type.Name, name, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("name", type.Name, name));
        }

        if (!string.Equals(type.Description, description, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("description", type.Description, description));
        }

        if (type.IsActive != isActive)
        {
            changes.Add(
                new FieldChange("isActive", type.IsActive ? "Yes" : "No", isActive ? "Yes" : "No")
            );
        }

        if (changes.Count > 0)
        {
            type.Change(name, description, isActive);
            activity.Record(ActivityAction.Updated, type, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(await LoanTypeResponse.LoadAsync(db, type, ct));
    }
}

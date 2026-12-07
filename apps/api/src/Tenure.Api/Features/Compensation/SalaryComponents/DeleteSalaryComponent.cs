using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.SalaryComponents;

/// <summary>
/// <c>DELETE /api/v1/salary-components/{id}</c>: a holder deletes a component nobody has; while it
/// is assigned the delete is refused with the number of people who have it (COMP-05, X-32).
/// </summary>
public static class DeleteSalaryComponent
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteSalaryComponent))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var component = await db.RequireAsync<SalaryComponent>(id, ct);
        var references = EntityReferences.Of(
            (
                "Employee",
                await db.Set<PayStructureComponent>().CountAsync(p => p.SalaryComponentId == id, ct)
            )
        );
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        db.Remove(component);
        activity.Record(ActivityAction.Deleted, component);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

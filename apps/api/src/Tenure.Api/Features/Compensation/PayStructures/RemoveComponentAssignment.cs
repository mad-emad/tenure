using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// <c>DELETE /api/v1/pay-structures/{employeeId}/components/{id}</c>: a holder removes one of
/// another person's assignments; removing deletes it (COMP-12, X-48).
/// </summary>
public static class RemoveComponentAssignment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{employeeId:guid}/components/{id:guid}", Handle)
            .WithName(nameof(RemoveComponentAssignment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<NoContent> Handle(
        Guid employeeId,
        Guid id,
        AppDbContext db,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var (employee, _) = await PayStructureEdits.RequireEditableAsync(
            db,
            access,
            clock,
            employeeId,
            ct
        );
        var assignment = await db.Set<PayStructureComponent>()
            .SingleOrDefaultAsync(a => a.Id == id && a.EmployeeId == employeeId, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        var name = await db.Set<SalaryComponent>()
            .Where(c => c.Id == assignment.SalaryComponentId)
            .Select(c => c.Name)
            .SingleAsync(ct);

        db.Remove(assignment);
        PayStructureEdits.Record(activity, employee, $"component {name} removed");
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

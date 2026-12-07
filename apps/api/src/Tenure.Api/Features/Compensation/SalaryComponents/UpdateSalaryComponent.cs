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
/// <c>PUT /api/v1/salary-components/{id}</c>: a holder renames, describes, switches on or off, or
/// changes the kind of a component. The kind is fixed while anyone has it, because a change would
/// move amounts between earnings and deductions (COMP-03, COMP-04).
/// </summary>
public static class UpdateSalaryComponent
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateSalaryComponent))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Ok<SalaryComponentResponse>> Handle(
        Guid id,
        SalaryComponentRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var component = await db.RequireAsync<SalaryComponent>(id, ct);
        var name = request.Name;
        var description = request.Description ?? "";
        var kind = request.Kind!.Value;
        var isActive = request.IsActive ?? true;
        if (await db.Set<SalaryComponent>().AnyAsync(c => c.Id != id && c.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        if (kind != component.Kind)
        {
            var people = await db.Set<PayStructureComponent>()
                .CountAsync(p => p.SalaryComponentId == id, ct);
            if (people > 0)
            {
                throw DomainException.InUse(EntityReferences.Of(("Employee", people)));
            }
        }

        List<FieldChange> changes = [];
        Compare(changes, "name", component.Name, name);
        Compare(changes, "description", component.Description, description);
        Compare(changes, "kind", component.Kind.ToString(), kind.ToString());
        Compare(changes, "isActive", Flag(component.IsActive), Flag(isActive));
        if (changes.Count > 0)
        {
            component.Change(name, description, kind, isActive);
            activity.Record(ActivityAction.Updated, component, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(await SalaryComponentResponse.LoadAsync(db, component, ct));
    }

    private static void Compare(List<FieldChange> changes, string field, string from, string to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }

    private static string Flag(bool value) => value ? "Yes" : "No";
}

using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>POST /api/v1/employees/{id}/clear-end-date</c>: clears an end date that is still today or
/// later (PPL-84). Clearing a past one is "Reactivate".
/// </summary>
public static class ClearEndDate
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/clear-end-date", Handle)
            .WithName(nameof(ClearEndDate))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        PeopleGuards guards,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        access.EnsureNotSelf(id);
        var person = await guards.LoadAsync(id, ct);
        PeopleGuards.EnsureState(person, LifecycleState.Invited, LifecycleState.Active);
        var employee = person.Employee;
        if (employee.EndDate is null)
        {
            throw DomainException.StateChanged(person.State);
        }

        var changes = new ChangeSet();
        changes.Add("endDate", employee.EndDate, null);
        changes.Add("endReason", employee.EndReason, null);
        employee.ClearEndDate();
        activity.Record(ActivityAction.Updated, employee, new ActivityDetails(changes.Changes));
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

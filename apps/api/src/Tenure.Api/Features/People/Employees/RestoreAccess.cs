using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>POST /api/v1/employees/{id}/restore-access</c>: allows a suspended Active person to sign in
/// again (PPL-46). Refused for oneself (X-48).
/// </summary>
public static class RestoreAccess
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/restore-access", Handle)
            .WithName(nameof(RestoreAccess))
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
        PeopleGuards.EnsureState(person, LifecycleState.Active);
        if (person.Account.AccessSuspendedAt is null)
        {
            throw DomainException.StateChanged(person.State);
        }

        person.Account.RestoreAccess();
        activity.Record(ActivityAction.AccessRestored, person.Employee);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

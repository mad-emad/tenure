using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>POST /api/v1/employees/{id}/suspend-access</c>: blocks an Active person's sign-in and ends
/// their sessions at once (PPL-45). Refused for oneself (X-48), for the last Admin or holder who
/// can act (PPL-49, PPL-86) and for the demo people (DEMO-22).
/// </summary>
public static class SuspendAccess
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/suspend-access", Handle)
            .WithName(nameof(SuspendAccess))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        PeopleGuards guards,
        OrphanedApprovals approvals,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        access.EnsureNotSelf(id);
        var person = await guards.LoadAsync(id, ct);
        PeopleGuards.EnsureState(person, LifecycleState.Active);
        if (person.Account.AccessSuspendedAt is not null)
        {
            throw DomainException.StateChanged(person.State);
        }

        await guards.EnsureNotDemoPersonAsync(id, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await guards.EnsureLeavesAdminsAsync(id, false, false, ct);
        person.Account.SuspendAccess(clock.Now);
        activity.Record(ActivityAction.AccessSuspended, person.Employee);
        await db.SaveChangesAsync(ct);

        // A suspended Admin decides nothing, so a Waiting step may have no decider left (X-47).
        await approvals.TakeOrphanedStepsAsync(ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}

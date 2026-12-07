using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>PUT /api/v1/employees/{id}/compensation-permission</c>: a holder grants or revokes the
/// compensation permission on another Admin (PPL-86, PROD-20). Refused for oneself (X-48), when it
/// would leave no holder who can act, and on the demo HR Admin (DEMO-22).
/// </summary>
public static class SetCompensationHolder
{
    public sealed record Request(bool Holds);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}/compensation-permission", Handle)
            .WithName(nameof(SetCompensationHolder))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<NoContent> Handle(
        Guid id,
        Request request,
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
        var account = person.Account;
        if (account.Kind != AccountKind.Admin)
        {
            throw new InvalidRequestException(
                "holds",
                "Only an Admin can hold the compensation permission."
            );
        }

        if (account.HasCompensationPermission == request.Holds)
        {
            return TypedResults.NoContent();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!request.Holds)
        {
            await guards.EnsureNotDemoPersonAsync(id, ct);
            await guards.EnsureLeavesAdminsAsync(id, true, false, ct);
        }

        PendingEntityMethods.SetCompensationPermission(db, account, request.Holds);
        activity.Record(
            request.Holds
                ? ActivityAction.CompensationPermissionGranted
                : ActivityAction.CompensationPermissionRevoked,
            person.Employee
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}

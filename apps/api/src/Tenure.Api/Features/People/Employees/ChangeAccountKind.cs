using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>PUT /api/v1/employees/{id}/account-kind</c>: an Admin makes another person an Admin or an
/// Employee (PPL-02, PPL-49, PPL-86). Becoming an Employee removes the compensation permission in
/// the same transaction. Refused for oneself (X-48), for the last Admin or holder who can act, and
/// for the demo people (DEMO-22).
/// </summary>
public static class ChangeAccountKind
{
    public sealed record Request(AccountKind Kind);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}/account-kind", Handle)
            .WithName(nameof(ChangeAccountKind))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        Access access,
        PeopleGuards guards,
        OrphanedApprovals approvals,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        access.EnsureNotSelf(id);
        var person = await guards.LoadAsync(id, ct);
        PeopleGuards.EnsureState(person, LifecycleState.Invited, LifecycleState.Active);
        var account = person.Account;
        if (account.Kind == request.Kind)
        {
            return TypedResults.NoContent();
        }

        await guards.EnsureNotDemoPersonAsync(id, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (request.Kind == AccountKind.Employee)
        {
            await guards.EnsureLeavesAdminsAsync(id, false, false, ct);
        }

        var changes = new ChangeSet();
        changes.Add("accountKind", account.Kind, request.Kind);
        changes.Add(
            "compensationPermission",
            account.HasCompensationPermission,
            account.HasCompensationPermission && request.Kind == AccountKind.Admin
        );
        account.ChangeKind(request.Kind);
        activity.Record(
            ActivityAction.AccountKindChanged,
            person.Employee,
            new ActivityDetails(changes.Changes)
        );
        await db.SaveChangesAsync(ct);

        // An Admin who is no longer one decides nothing as an Admin (X-47).
        await approvals.TakeOrphanedStepsAsync(ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}

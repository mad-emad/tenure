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
/// <c>POST /api/v1/employees/{id}/password-reset-link</c>: an Admin issues a password-reset link
/// for an Active person, delivered like an invitation (PPL-25, SEC-21, SEC-22). The Admin never
/// sets or sees a password.
/// </summary>
public static class IssuePasswordResetLink
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/password-reset-link", Handle)
            .WithName(nameof(IssuePasswordResetLink))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<LinkDelivery>> Handle(
        Guid id,
        AppDbContext db,
        PeopleGuards guards,
        LinkIssuer links,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var person = await guards.LoadAsync(id, ct);
        PeopleGuards.EnsureState(person, LifecycleState.Active);
        // SEC-19: a reset link is valid only for an account that is not suspended.
        if (person.Account.AccessSuspendedAt is not null)
        {
            throw DomainException.StateChanged(person.State);
        }

        var organization = await guards.OrganizationAsync(ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var pending = await links.PrepareAsync(
            person.Employee,
            person.Account,
            TokenPurpose.PasswordReset,
            organization.Name,
            ct
        );
        activity.Record(ActivityAction.PasswordResetLinkIssued, person.Employee);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Ok(await links.DeliverAsync(pending, ct));
    }
}

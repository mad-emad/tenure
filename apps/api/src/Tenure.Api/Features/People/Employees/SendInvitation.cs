using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>POST /api/v1/employees/{id}/invitation</c>: "Send invitation" or "Resend invitation" for an
/// Invited person (PPL-20, PPL-21, PPL-41). The answer says whether it was emailed or gives the
/// link to copy (PPL-22, 05-architecture.md §5.2).
/// </summary>
public static class SendInvitation
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/invitation", Handle)
            .WithName(nameof(SendInvitation))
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
        PeopleGuards.EnsureState(person, LifecycleState.Invited);
        var organization = await guards.OrganizationAsync(ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var pending = await links.PrepareAsync(
            person.Employee,
            person.Account,
            TokenPurpose.Invitation,
            organization.Name,
            ct
        );
        activity.Record(ActivityAction.InvitationIssued, person.Employee);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Ok(await links.DeliverAsync(pending, ct));
    }
}

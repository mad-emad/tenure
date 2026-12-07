using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>POST /api/v1/employees/invitations</c>: "Invite selected" from the people list (PPL-20).
/// Every selected person must be Invited; the invitations are issued together, then each is
/// delivered (PPL-22).
/// </summary>
public static class SendInvitations
{
    public const int MaxPeople = 100;

    public sealed record Request
    {
        [Required, Length(1, MaxPeople)]
        public required IReadOnlyList<Guid> EmployeeIds { get; init; }
    }

    public sealed record Item(Guid EmployeeId, string Name, LinkDelivery Delivery);

    public sealed record Response(IReadOnlyList<Item> Items);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/invitations", Handle)
            .WithName(nameof(SendInvitations))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        Request request,
        AppDbContext db,
        PeopleGuards guards,
        LinkIssuer links,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var ids = request.EmployeeIds.Distinct().ToList();
        await db.RequireReferencesAsync<Employee>(ids, "employeeIds", ct);
        List<Person> people = [];
        foreach (var id in ids)
        {
            var person = await guards.LoadAsync(id, ct);
            PeopleGuards.EnsureState(person, LifecycleState.Invited);
            people.Add(person);
        }

        var organization = await guards.OrganizationAsync(ct);
        List<(Person Person, PendingLink Link)> pending = [];
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        foreach (var person in people)
        {
            var link = await links.PrepareAsync(
                person.Employee,
                person.Account,
                TokenPurpose.Invitation,
                organization.Name,
                ct
            );
            activity.Record(ActivityAction.InvitationIssued, person.Employee);
            pending.Add((person, link));
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        List<Item> items = [];
        foreach (var (person, link) in pending)
        {
            items.Add(
                new Item(
                    person.Employee.Id,
                    person.Employee.Name,
                    await links.DeliverAsync(link, ct)
                )
            );
        }

        return TypedResults.Ok(new Response(items));
    }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>PUT /api/v1/employees/{id}/work-email</c>: an Admin changes a person's work email, which is
/// their sign-in name, unique in the organization (PPL-05, AUTHZ-31). Refused for the demo people
/// (DEMO-22).
/// </summary>
public static class ChangeWorkEmail
{
    public sealed record Request
    {
        [Required, StringLength(Account.EmailMaxLength), EmailAddress]
        public required string WorkEmail
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}/work-email", Handle)
            .WithName(nameof(ChangeWorkEmail))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        PeopleGuards guards,
        PersonWriter writer,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var person = await guards.LoadAsync(id, ct);
        var account = person.Account;
        if (string.Equals(account.Email, request.WorkEmail, StringComparison.Ordinal))
        {
            return TypedResults.NoContent();
        }

        await guards.EnsureNotDemoPersonAsync(id, ct);
        await writer.EnsureEmailFreeAsync(request.WorkEmail, id, "workEmail", ct);
        var changes = new ChangeSet();
        changes.Add("workEmail", account.Email, request.WorkEmail);
        await writer.ChangeWorkEmailAsync(account, request.WorkEmail, ct);
        activity.Record(
            ActivityAction.Updated,
            person.Employee,
            new ActivityDetails(changes.Changes)
        );
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

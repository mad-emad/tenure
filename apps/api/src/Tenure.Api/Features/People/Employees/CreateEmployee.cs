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
/// <c>POST /api/v1/employees</c>: "Add person" (PPL-30, PPL-40). Every part is validated first;
/// then the person, the number, the first shift assignment, the account and the invitation are
/// written in one transaction. The invitation is delivered after the commit (PPL-22).
/// </summary>
public static class CreateEmployee
{
    public sealed record Request : PersonDetailsRequest
    {
        [Required, StringLength(Account.EmailMaxLength), EmailAddress]
        public required string WorkEmail
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public required Guid ShiftId { get; init; }

        /// <summary>"Send invitation now", ticked by default (PPL-40).</summary>
        public bool SendInvitation { get; init; } = true;
    }

    public sealed record Response(Guid Id, string EmployeeNumber, LinkDelivery? Invitation);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateEmployee))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<Response>> Handle(
        Request request,
        AppDbContext db,
        PersonWriter writer,
        PeopleGuards guards,
        LinkIssuer links,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var fields = request.ToFields(request.WorkEmail);
        await writer.ValidateAsync(fields, request.ShiftId, ct);

        PendingLink? pending = null;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var (employee, account) = await writer.AddAsync(fields, request.ShiftId, ct);
        activity.Record(ActivityAction.Created, employee);
        if (request.SendInvitation)
        {
            var organization = await guards.OrganizationAsync(ct);
            pending = await links.PrepareAsync(
                employee,
                account,
                TokenPurpose.Invitation,
                organization.Name,
                ct
            );
            activity.Record(ActivityAction.InvitationIssued, employee);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var delivery = pending is null ? null : await links.DeliverAsync(pending, ct);
        return TypedResults.Created(
            $"/api/v1/employees/{employee.Id}",
            new Response(employee.Id, employee.EmployeeNumber, delivery)
        );
    }
}

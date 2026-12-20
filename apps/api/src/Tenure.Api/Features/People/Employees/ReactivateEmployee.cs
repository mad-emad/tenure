using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>POST /api/v1/employees/{id}/reactivate</c>: rehires an Ended person from a new joining date
/// with a first shift, keeping the number, work email, account and history (PPL-47, PPL-85). A
/// person whose account was never activated becomes Invited and is sent an invitation.
/// </summary>
public static class ReactivateEmployee
{
    public sealed record Request
    {
        public required DateOnly JoiningDate { get; init; }

        public required Guid ShiftId { get; init; }

        public required Guid CompanyId { get; init; }

        public Guid? DepartmentId { get; init; }

        [StringLength(Employee.JobTitleMaxLength)]
        public string? JobTitle
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public Guid? ReportingManagerId { get; init; }
    }

    public sealed record Response(LifecycleState State, LinkDelivery? Invitation);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/reactivate", Handle)
            .WithName(nameof(ReactivateEmployee))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        Access access,
        PeopleGuards guards,
        PersonWriter writer,
        LinkIssuer links,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        access.EnsureNotSelf(id);
        var person = await guards.LoadAsync(id, ct);
        PeopleGuards.EnsureState(person, LifecycleState.Ended);
        var employee = person.Employee;
        await ValidateAsync(request, employee, db, writer, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (request.ReportingManagerId is { } managerId)
        {
            await guards.EnsureManagerAsync(id, managerId, "reportingManagerId", ct);
        }

        var changes = Compare(employee, request);
        employee.Reactivate(request.JoiningDate);
        employee.ChangeEmployment(
            request.CompanyId,
            request.JobTitle ?? "",
            request.JoiningDate,
            employee.WorkType,
            employee.TimeType,
            employee.NoticePeriod,
            employee.WorkLocation
        );
        employee.AssignDepartment(request.DepartmentId);
        employee.ReportTo(request.ReportingManagerId);
        db.Add(new ShiftAssignment(id, request.ShiftId, request.JoiningDate, ""));
        activity.Record(
            ActivityAction.Reactivated,
            employee,
            new ActivityDetails(await changes.NamedAsync(db, ct))
        );

        var activated = person.Account.ActivatedAt is not null;
        PendingLink? pending = null;
        if (!activated)
        {
            var organization = await guards.OrganizationAsync(ct);
            pending = await links.PrepareAsync(
                employee,
                person.Account,
                TokenPurpose.Invitation,
                organization.Name,
                ct
            );
            activity.Record(ActivityAction.InvitationIssued, employee);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var delivery = pending is null ? null : await links.DeliverAsync(pending, ct);
        return TypedResults.Ok(
            new Response(activated ? LifecycleState.Active : LifecycleState.Invited, delivery)
        );
    }

    private static async Task ValidateAsync(
        Request request,
        Employee employee,
        AppDbContext db,
        PersonWriter writer,
        CancellationToken ct
    )
    {
        if (request.JoiningDate <= employee.EndDate)
        {
            throw new InvalidRequestException(
                "joiningDate",
                "The new joining date must be after the previous end date."
            );
        }

        writer.EnsureJoiningDate(request.JoiningDate, "joiningDate");
        await db.RequireReferenceAsync<Shift>(request.ShiftId, "shiftId", ct);
        await db.RequireReferenceAsync<Company>(request.CompanyId, "companyId", ct);
        if (request.DepartmentId is { } departmentId)
        {
            await db.RequireReferenceAsync<Department>(departmentId, "departmentId", ct);
        }
    }

    private static ChangeSet Compare(Employee employee, Request request)
    {
        var changes = new ChangeSet();
        changes.Add("joiningDate", employee.JoiningDate, request.JoiningDate);
        changes.Add("endDate", employee.EndDate, null);
        changes.Add("endReason", employee.EndReason, null);
        changes.Add("companyId", employee.CompanyId, request.CompanyId);
        changes.Add("departmentId", employee.DepartmentId, request.DepartmentId);
        changes.Add("jobTitle", employee.JobTitle, request.JobTitle ?? "");
        changes.Add("reportingManagerId", employee.ReportingManagerId, request.ReportingManagerId);
        return changes;
    }
}

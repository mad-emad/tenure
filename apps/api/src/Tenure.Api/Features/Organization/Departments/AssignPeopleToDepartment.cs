using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Organization.Departments;

/// <summary>
/// <c>POST /api/v1/departments/{id}/assign</c>: an Admin puts the chosen people of this
/// organization in the department, in one transaction, with one audit event per person whose
/// department changed (02-rules/organization.md ORG-22, ORG-24).
/// </summary>
public static class AssignPeopleToDepartment
{
    public const int MaxPeople = 500;

    public sealed record Request
    {
        [Required, Length(1, MaxPeople)]
        public required IReadOnlyList<Guid> EmployeeIds { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/assign", Handle)
            .WithName(nameof(AssignPeopleToDepartment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var department = await db.RequireAsync<Department>(id, ct);
        // Resolved as a set inside the organization (04-security.md ISO-12).
        var people = await db.RequireReferencesAsync<Employee>(
            request.EmployeeIds,
            "employeeIds",
            ct
        );
        var moving = people.Where(p => p.DepartmentId != id).ToList();
        if (moving.Count == 0)
        {
            return TypedResults.NoContent();
        }

        var previous = moving.Select(p => p.DepartmentId).OfType<Guid>().ToList();
        var names = await db.Set<Department>()
            .AsNoTracking()
            .Where(d => previous.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.Name, ct);
        foreach (var person in moving)
        {
            var from = person.DepartmentId is { } old ? names.GetValueOrDefault(old) : null;
            person.AssignDepartment(id);
            activity.Record(
                ActivityAction.Updated,
                person,
                new ActivityDetails([new FieldChange("department", from, department.Name)])
            );
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}

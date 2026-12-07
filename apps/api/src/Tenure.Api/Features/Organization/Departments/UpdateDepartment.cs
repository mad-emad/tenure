using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Departments;

/// <summary>
/// <c>PUT /api/v1/departments/{id}</c>: an Admin renames a department or changes its description;
/// the new name must not be another department's (02-rules/organization.md ORG-20, ORG-24).
/// </summary>
public static class UpdateDepartment
{
    public sealed record Request
    {
        [Required, StringLength(Department.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(Department.DescriptionMaxLength)]
        public string? Description
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateDepartment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<DepartmentResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        // A route id that does not resolve in the organization is 404 (05-architecture.md §3.6).
        var department = await db.RequireAsync<Department>(id, ct);
        var name = request.Name;
        var description = request.Description ?? "";
        if (await db.Set<Department>().AnyAsync(d => d.Id != id && d.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        // The audit event lists each changed field with its old and new value (ACT-01).
        List<FieldChange> changes = [];
        if (!string.Equals(department.Name, name, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("name", department.Name, name));
        }

        if (!string.Equals(department.Description, description, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("description", department.Description, description));
        }

        if (changes.Count > 0)
        {
            department.Change(name, description);
            activity.Record(ActivityAction.Updated, department, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(DepartmentResponse.From(department));
    }
}

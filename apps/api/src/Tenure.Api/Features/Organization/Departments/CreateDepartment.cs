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
/// <c>POST /api/v1/departments</c>: an Admin adds a department whose name is not yet used,
/// ignoring letter case (02-rules/organization.md ORG-20, ORG-24).
/// </summary>
public static class CreateDepartment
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
            .MapPost("", Handle)
            .WithName(nameof(CreateDepartment))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<DepartmentResponse>> Handle(
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var name = request.Name;

        // The column's collation makes this comparison case-insensitive, like the unique index.
        if (await db.Set<Department>().AnyAsync(d => d.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var department = new Department(name, request.Description);
        db.Add(department);
        activity.Record(ActivityAction.Created, department);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/departments/{department.Id}",
            DepartmentResponse.From(department)
        );
    }
}

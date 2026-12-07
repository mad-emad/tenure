using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Departments;

/// <summary>
/// <c>GET /api/v1/departments/{id}</c>: one department. The lookup is filtered, so a department of
/// another organization is not found (04-security.md ISO-09).
/// </summary>
public static class GetDepartment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetDepartment))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Results<Ok<DepartmentResponse>, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var department = await db.Set<Department>()
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DepartmentResponse(d.Id, d.Name, d.Description))
            .SingleOrDefaultAsync(ct);

        return department is null ? TypedResults.NotFound() : TypedResults.Ok(department);
    }
}

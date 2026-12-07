using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Departments;

/// <summary>
/// <c>GET /api/v1/departments/options</c>: every department as <c>{ id, name }</c> for a select,
/// unpaged and sorted by name (05-architecture.md API-59).
/// </summary>
public static class ListDepartmentOptions
{
    public sealed record Item(Guid Id, string Name);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListDepartmentOptions))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<List<Item>>> Handle(AppDbContext db, CancellationToken ct)
    {
        var options = await db.Set<Department>()
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .ThenBy(d => d.Id)
            .Select(d => new Item(d.Id, d.Name))
            .ToListAsync(ct);

        return TypedResults.Ok(options);
    }
}

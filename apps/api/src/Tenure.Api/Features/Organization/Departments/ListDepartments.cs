using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Organization.Departments;

/// <summary>
/// <c>GET /api/v1/departments</c>: the paged department list, searched on the name, with the
/// number of people in each whose employment has not ended (02-rules/organization.md ORG-25).
/// </summary>
public static class ListDepartments
{
    public sealed record Item(Guid Id, string Name, string Description, int PeopleCount);

    private static readonly SortKeys<Department> Sorts = new("name") { ["name"] = d => d.Name };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListDepartments))
            .WithDescription("`q` searches the department name.")
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;

        var page = await db.Set<Department>()
            .AsNoTracking()
            .WhereSearch(paging.Q, d => d.Name)
            .SortBy(paging.Sort, Sorts)
            .Select(d => new Item(
                d.Id,
                d.Name,
                d.Description,
                db.Set<Employee>()
                    .Count(e => e.DepartmentId == d.Id && (e.EndDate == null || e.EndDate >= today))
            ))
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(page);
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.SalaryComponents;

/// <summary>
/// <c>GET /api/v1/salary-components</c>: the component catalogue, active or not, for every Admin
/// (02-rules/compensation-and-loans.md COMP-02), filterable by kind.
/// </summary>
public static class ListSalaryComponents
{
    private static readonly SortKeys<SalaryComponent> Sorts = new("name")
    {
        ["name"] = c => c.Name,
        ["kind"] = c => c.Kind,
        ["isActive"] = c => c.IsActive,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListSalaryComponents))
            .WithDescription(
                "`q` searches the component name. Sort by `name`, `kind` or `isActive`."
            )
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<SalaryComponentResponse>>> Handle(
        [AsParameters] PagedRequest paging,
        SalaryComponentKind? kind,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var components = db.Set<SalaryComponent>().AsNoTracking();
        if (kind is { } wanted)
        {
            components = components.Where(c => c.Kind == wanted);
        }

        var page = await components
            .WhereSearch(paging.Q, c => c.Name)
            .SortBy(paging.Sort, Sorts)
            .Select(c => new SalaryComponentResponse(
                c.Id,
                c.Name,
                c.Description,
                c.Kind,
                c.IsActive,
                db.Set<PayStructureComponent>().Count(p => p.SalaryComponentId == c.Id)
            ))
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(page);
    }
}

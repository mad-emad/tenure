using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>GET /api/v1/employees/directory</c>: the people whose employment has not ended, as cards,
/// for anyone signed in (PPL-60, PPL-63). It also feeds the command search and person pickers.
/// </summary>
public static class ListDirectory
{
    private static readonly SortKeys<EmployeeRow> Sorts = new("name") { ["name"] = r => r.Name };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/directory", Handle)
            .WithName(nameof(ListDirectory))
            .WithDescription("`q` searches the full name, job title and work email.")
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<EmployeeCard>>> Handle(
        [AsParameters] PagedRequest paging,
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? departmentId,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var page = await EmployeeRows
            .Query(db)
            .InStates([LifecycleState.Invited, LifecycleState.Active], clock.Today)
            .Filtered(companyId, departmentId, accountKind: null)
            .WhereSearch(paging.Q, r => r.Name, r => r.JobTitle, r => r.WorkEmail)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(
            new PagedResponse<EmployeeCard>(
                [.. page.Items.Select(ToCard)],
                page.Total,
                page.Page,
                page.PageSize
            )
        );
    }

    internal static EmployeeCard ToCard(EmployeeRow r) =>
        new(r.Id, r.Name, r.JobTitle, r.DepartmentName, r.WorkEmail, r.PictureUrl);
}

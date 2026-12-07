using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>GET /api/v1/employees</c>: the people list of the Organization area, Admin only (PPL-61),
/// with the invitation state of each Invited person (PPL-24). No private-profile or pay field
/// (PPL-63).
/// </summary>
public static class ListEmployees
{
    public sealed record Item(
        Guid Id,
        string Name,
        string EmployeeNumber,
        string JobTitle,
        string CompanyName,
        string? DepartmentName,
        string? ReportingManagerName,
        LifecycleState State,
        DateOnly? LeavingOn,
        bool AccessSuspended,
        AccountKind AccountKind,
        InvitationState? InvitationState,
        DateTimeOffset? InvitationExpiresAt,
        string? PictureUrl
    );

    internal static readonly SortKeys<EmployeeRow> Sorts = new("name")
    {
        ["name"] = r => r.Name,
        ["employeeNumber"] = r => r.EmployeeNumber,
        ["jobTitle"] = r => r.JobTitle,
        ["company"] = r => r.CompanyName,
        ["department"] = r => r.DepartmentName,
        ["joiningDate"] = r => r.JoiningDate,
    };

    internal static readonly LifecycleState[] DefaultStates =
    [
        LifecycleState.Invited,
        LifecycleState.Active,
    ];

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListEmployees))
            .WithDescription(
                "`q` searches the full name, employee number, job title and work email. "
                    + "`state` defaults to Invited and Active."
            )
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? departmentId,
        [FromQuery, MaxLength(3)] LifecycleState[]? state,
        [FromQuery] AccountKind? accountKind,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var page = await Matching(db, paging, companyId, departmentId, state, accountKind, today)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        var now = clock.Now;
        return TypedResults.Ok(
            new PagedResponse<Item>(
                [.. page.Items.Select(r => ToItem(r, today, now))],
                page.Total,
                page.Page,
                page.PageSize
            )
        );
    }

    /// <summary>The rows the list and its export share (X-51).</summary>
    internal static IQueryable<EmployeeRow> Matching(
        AppDbContext db,
        PagedRequest paging,
        Guid? companyId,
        Guid? departmentId,
        LifecycleState[]? state,
        AccountKind? accountKind,
        DateOnly today
    ) =>
        EmployeeRows
            .Query(db)
            .InStates(state is { Length: > 0 } ? state : DefaultStates, today)
            .Filtered(companyId, departmentId, accountKind)
            .WhereSearch(
                paging.Q,
                r => r.Name,
                r => r.EmployeeNumber,
                r => r.JobTitle,
                r => r.WorkEmail
            );

    internal static Item ToItem(EmployeeRow r, DateOnly today, DateTimeOffset now)
    {
        var state = r.StateOn(today);
        var invitation =
            state == LifecycleState.Invited
                ? PeopleRules.InvitationStateOf(r.InvitationExpiresAt, now)
                : (InvitationState?)null;
        return new Item(
            r.Id,
            r.Name,
            r.EmployeeNumber,
            r.JobTitle,
            r.CompanyName,
            r.DepartmentName,
            r.ReportingManagerName,
            state,
            state == LifecycleState.Ended ? null : r.EndDate,
            r.AccessSuspended,
            r.Kind,
            invitation,
            invitation is null ? null : r.InvitationExpiresAt,
            r.PictureUrl
        );
    }
}

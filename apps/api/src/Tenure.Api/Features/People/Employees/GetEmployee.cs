using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>GET /api/v1/employees/{id}</c>: what anyone signed in sees of a person: the directory card
/// and the reporting line (PPL-62, AUTHZ-28). A person whose employment has ended has left the
/// directory for non-Admins (PPL-82) and is "not found" for them.
/// </summary>
public static class GetEmployee
{
    public sealed record Response(
        EmployeeCard Card,
        EmployeeCard? ReportingManager,
        IReadOnlyList<EmployeeCard> DirectReports,
        Capabilities Can
    );

    /// <summary>What the caller may open from here; the web app shows only these (rule 6).</summary>
    public sealed record Capabilities(bool ViewProfile);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetEmployee))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Results<Ok<Response>, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        CurrentUser user,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var visible = EmployeeRows.Query(db).AsNoTracking();
        if (!access.IsAdmin)
        {
            var me = user.EmployeeId;
            visible = visible.Where(r => r.Id == me || r.EndDate == null || r.EndDate >= today);
        }

        var person = await visible.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (person is null)
        {
            return TypedResults.NotFound();
        }

        var current = visible.Where(r => r.EndDate == null || r.EndDate >= today);
        var manager = person.ReportingManagerId is { } managerId
            ? await current.SingleOrDefaultAsync(r => r.Id == managerId, ct)
            : null;
        var reports = await current
            .Where(r => r.ReportingManagerId == id)
            .OrderBy(r => r.Name)
            .ThenBy(r => r.Id)
            .ToListAsync(ct);

        return TypedResults.Ok(
            new Response(
                ListDirectory.ToCard(person),
                manager is null ? null : ListDirectory.ToCard(manager),
                [.. reports.Select(ListDirectory.ToCard)],
                new Capabilities(access.IsAdmin || access.IsSelf(id))
            )
        );
    }
}

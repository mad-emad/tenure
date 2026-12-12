using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits.Domain;

namespace Tenure.Api.Features.Exits.Requests;

/// <summary>
/// <c>GET /api/v1/exits/counts</c>: returns server-computed counts for the four Admin exit list
/// tabs under the active filters (EXIT-32).
/// </summary>
public static class GetExitCounts
{
    public sealed record Filter
    {
        public ExitKind? Kind { get; init; }
        public Guid? CompanyId { get; init; }
        public Guid? DepartmentId { get; init; }

        [StringLength(100)]
        public string? Q
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public sealed record Response(int Waiting, int InExitProcess, int Exited, int Rejected);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/counts", Handle)
            .WithName(nameof(GetExitCounts))
            .WithDescription("`q` searches employee name and number.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        [AsParameters] Filter filter,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        // One COUNT per tab in the database, through the list's own tab predicates, so a count
        // always equals the total of its tab and no exit row is loaded (EXIT-32).
        var today = clock.Today;
        var query = ListExits
            .BuildBaseQuery(db, filter.Kind, filter.CompanyId, filter.DepartmentId)
            .WhereSearch(filter.Q, r => r.EmployeeName, r => r.EmployeeNumber);
        var waiting = await ListExits.ApplyTabFilter(query, ExitTab.Waiting, today).CountAsync(ct);
        var inExitProcess = await ListExits
            .ApplyTabFilter(query, ExitTab.InExitProcess, today)
            .CountAsync(ct);
        var exited = await ListExits.ApplyTabFilter(query, ExitTab.Exited, today).CountAsync(ct);
        var rejected = await ListExits
            .ApplyTabFilter(query, ExitTab.Rejected, today)
            .CountAsync(ct);

        return TypedResults.Ok(new Response(waiting, inExitProcess, exited, rejected));
    }
}

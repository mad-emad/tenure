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
        var today = clock.Today;
        var rows = await ListExits
            .BuildBaseQuery(db, filter.Kind, filter.CompanyId, filter.DepartmentId)
            .WhereSearch(filter.Q, r => r.EmployeeName, r => r.EmployeeNumber)
            .Select(r => new { r.Status, r.LastWorkingDate })
            .ToListAsync(ct);

        var waiting = 0;
        var inExitProcess = 0;
        var exited = 0;
        var rejected = 0;
        foreach (var row in rows)
        {
            switch (ExitsRules.TabOf(row.Status, row.LastWorkingDate, today))
            {
                case ExitTab.Waiting:
                    waiting++;
                    break;
                case ExitTab.InExitProcess:
                    inExitProcess++;
                    break;
                case ExitTab.Exited:
                    exited++;
                    break;
                case ExitTab.Rejected:
                    rejected++;
                    break;
            }
        }

        return TypedResults.Ok(new Response(waiting, inExitProcess, exited, rejected));
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>GET /api/v1/employees/form-options</c>: the companies and shifts the person forms offer.
/// Interim: it stands in for the company and shift option lists of WP-10 and WP-12 until they
/// land, and is then removed (integrator request in the WP-11 report).
/// </summary>
public static class ListPersonFormOptions
{
    public sealed record Choice(Guid Id, string Name);

    public sealed record Response(IReadOnlyList<Choice> Companies, IReadOnlyList<Choice> Shifts);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/form-options", Handle)
            .WithName(nameof(ListPersonFormOptions))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(AppDbContext db, CancellationToken ct)
    {
        var companies = await db.Set<Company>()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(c => new Choice(c.Id, c.Name))
            .ToListAsync(ct);
        var shifts = await db.Set<Shift>()
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Select(s => new Choice(s.Id, s.Name))
            .ToListAsync(ct);
        return TypedResults.Ok(new Response(companies, shifts));
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.SalaryComponents;

/// <summary>
/// <c>GET /api/v1/salary-components/options</c>: the active components, the only ones that can be
/// newly assigned (COMP-04, COMP-11), unpaged and sorted by name.
/// </summary>
public static class ListSalaryComponentOptions
{
    public sealed record Item(Guid Id, string Name, SalaryComponentKind Kind);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListSalaryComponentOptions))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<List<Item>>> Handle(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(
            await db.Set<SalaryComponent>()
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Select(c => new Item(c.Id, c.Name, c.Kind))
                .ToListAsync(ct)
        );
}

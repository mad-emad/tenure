using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>
/// <c>GET /api/v1/companies/options</c>: every company's id, name and parent for a select, for
/// anyone signed in (ORG-14, 04-security.md "names, parent company"; API-59).
/// </summary>
public static class ListCompanyOptions
{
    public sealed record Item(Guid Id, string Name, Guid? ParentCompanyId);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListCompanyOptions))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<List<Item>>> Handle(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(
            await db.Set<Company>()
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Select(c => new Item(c.Id, c.Name, c.ParentCompanyId))
                .ToListAsync(ct)
        );
}

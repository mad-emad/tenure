using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>
/// <c>GET /api/v1/companies/{id}</c>: the full company record, for Admins only (ORG-14). Everyone
/// else reads company names through <c>/options</c>.
/// </summary>
public static class GetCompany
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetCompany))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Results<Ok<CompanyResponse>, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    ) =>
        await CompanyResponse.ReadAsync(db, id, clock.Today, ct) is { } company
            ? TypedResults.Ok(company)
            : TypedResults.NotFound();
}

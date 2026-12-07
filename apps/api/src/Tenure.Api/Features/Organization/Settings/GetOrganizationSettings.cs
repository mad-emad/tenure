using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization.Settings;

/// <summary>
/// <c>GET /api/v1/organization</c>: the settings an Admin edits (ORG-07). Everyone else reads the
/// name, logo, time zone and currency from the session (API-75).
/// </summary>
public static class GetOrganizationSettings
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetOrganizationSettings))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<OrganizationSettingsResponse>> Handle(
        AppDbContext db,
        CancellationToken ct
    ) => TypedResults.Ok(await ReadAsync(db, ct));

    internal static async Task<OrganizationSettingsResponse> ReadAsync(
        AppDbContext db,
        CancellationToken ct
    )
    {
        var organization = await db.CurrentOrganization.AsNoTracking().SingleAsync(ct);
        var logo = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.OrganizationLogo)
            .Select(f => (Guid?)f.Id)
            .FirstOrDefaultAsync(ct);
        return new OrganizationSettingsResponse(
            organization.Name,
            organization.TimeZone,
            organization.Currency,
            organization.EmployeeNumberPrefix,
            organization.NextEmployeeNumber,
            OrganizationImages.Url(logo),
            !await CurrencyUse.AnyAmountAsync(db, ct)
        );
    }
}

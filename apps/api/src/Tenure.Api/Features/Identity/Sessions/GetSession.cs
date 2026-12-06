using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Identity.Sessions;

/// <summary><c>GET /api/v1/session</c>: what the web app needs to render the shell (05-architecture.md API-75).</summary>
public static class GetSession
{
    public sealed record Response(User User, Organization Organization, Capabilities Capabilities);

    public sealed record User(
        Guid Id,
        Guid EmployeeId,
        string DisplayName,
        string Email,
        string? PictureUrl
    );

    public sealed record Organization(
        string Name,
        string? LogoUrl,
        string TimeZone,
        string Currency,
        bool IsDemo,
        DateTimeOffset? DemoEndsAt,
        DemoPerson? DemoPerson
    );

    public sealed record Capabilities(
        bool IsAdmin,
        bool IsManager,
        bool HasCompensationPermission,
        bool HasFeedbackRequests
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetSession))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        CurrentUser user,
        Access access,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var me = user.EmployeeId;
        var organization = await db.Set<Features.Organization.Domain.Organization>()
            .AsNoTracking()
            .Select(o => new
            {
                o.Name,
                o.TimeZone,
                o.Currency,
                o.IsDemo,
                o.DemoExpiresAt,
                o.DemoAdminId,
                o.DemoTeamLeadId,
                o.DemoContributorId,
            })
            .SingleAsync(ct);

        var files = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f =>
                (f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == me)
                || f.OwnerKind == FileOwnerKind.OrganizationLogo
            )
            .Select(f => new { f.Id, f.OwnerKind })
            .ToListAsync(ct);

        DemoPerson? demoPerson =
            !organization.IsDemo ? null
            : me == organization.DemoAdminId ? DemoPerson.HrAdmin
            : me == organization.DemoTeamLeadId ? DemoPerson.TeamLead
            : me == organization.DemoContributorId ? DemoPerson.Contributor
            : null;

        return TypedResults.Ok(
            new Response(
                new User(
                    me,
                    me,
                    user.DisplayName,
                    user.Email,
                    FileUrl(files.Find(f => f.OwnerKind == FileOwnerKind.EmployeePicture)?.Id)
                ),
                new Organization(
                    organization.Name,
                    FileUrl(files.Find(f => f.OwnerKind == FileOwnerKind.OrganizationLogo)?.Id),
                    organization.TimeZone,
                    organization.Currency,
                    organization.IsDemo,
                    organization.IsDemo ? organization.DemoExpiresAt : null,
                    demoPerson
                ),
                new Capabilities(
                    access.IsAdmin,
                    await access.HasDirectReportsAsync(ct),
                    access.HasCompensationPermission,
                    // Candidate tasks arrive with the Hiring package (DASH-25); until then none exist.
                    HasFeedbackRequests: false
                )
            )
        );
    }

    private static string? FileUrl(Guid? id) => id is { } file ? $"/api/v1/files/{file}" : null;
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// <c>GET /api/v1/demo</c> (09-demo.md DEMO-33): the live demo session's person, the three people,
/// the expiry and the changes left; 404 without a live demo session, so the page can tell a
/// returning visitor from a new one without creating anything (DEMO-01).
/// </summary>
public static class GetDemo
{
    public sealed record Response(
        DemoPersonKey CurrentPerson,
        IReadOnlyList<DemoPersonCard> People,
        DateTimeOffset ExpiresAt,
        int ChangesLeft
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetDemo))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AllowAnonymous()
            .ToleratesEndedDemo();

    internal static async Task<Ok<Response>> Handle(
        CurrentUser user,
        AppDbContext db,
        CancellationToken ct
    )
    {
        if (!user.IsSignedIn || !user.IsDemoOrganization)
        {
            throw new DomainException(CommonErrors.NotFound);
        }

        var organization = await db.CurrentOrganization.AsNoTracking().SingleAsync(ct);
        // Only the three demo people can hold a session in a demo organization (SEC-40).
        var current = DemoStory.KeyOf(organization, user.EmployeeId) ?? DemoPersonKey.HrAdmin;
        return TypedResults.Ok(
            new Response(
                current,
                await DemoStory.PeopleAsync(db, organization, ct),
                organization.DemoExpiresAt!.Value,
                DemoBudget.ChangesLeft(organization.DemoChangesUsed)
            )
        );
    }
}

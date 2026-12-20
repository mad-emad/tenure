using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// Issues the ordinary session cookie of one demo person (04-security.md SEC-36 to SEC-39,
/// 09-demo.md DEMO-25, DEMO-26). The person's user id comes from the organization row (DEMO-20),
/// the cookie ends 24 hours after the organization's expiry without sliding, and the entry is
/// recorded as a sign-in of that person (DASH-16, DM-37) and in the audit trail (SEC-81).
/// </summary>
public sealed class DemoSessions(DemoScope scopes, SessionIssuer sessions, TimeProvider clock)
{
    /// <summary>Signs this browser in as <paramref name="person"/> of the demo organization.</summary>
    public async Task EnterAsync(Guid organizationId, DemoPersonKey person, CancellationToken ct)
    {
        await using var scope = await scopes.EnterAsync(organizationId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var organization = await db.CurrentOrganization.AsNoTracking().SingleAsync(ct);
        var userId = DemoStory.IdOf(organization, person);
        var account = await db.Set<Account>().AsNoTracking().SingleAsync(a => a.Id == userId, ct);
        var employee = await db.Set<Employee>().AsNoTracking().SingleAsync(e => e.Id == userId, ct);
        scope.ServiceProvider.GetRequiredService<CurrentUser>().ActAs(employee.Id, employee.Name);

        db.Add(new SignInEvent(account.Id, clock.GetUtcNow()));
        scope
            .ServiceProvider.GetRequiredService<IActivityLog>()
            .Record(ActivityAction.SignedIn, employee);
        await db.SaveChangesAsync(ct);
        await sessions.SignInAsync(account, organization.DemoExpiresAt);
    }

    /// <summary>The body of a start or a replay, read from the organization's rows (DEMO-10).</summary>
    public async Task<DemoStartResponse> DescribeAsync(Guid organizationId, CancellationToken ct)
    {
        await using var scope = await scopes.EnterAsync(organizationId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var organization = await db.CurrentOrganization.AsNoTracking().SingleAsync(ct);
        return await DescribeAsync(db, organization, ct);
    }

    internal static async Task<DemoStartResponse> DescribeAsync(
        AppDbContext db,
        OrganizationRow organization,
        CancellationToken ct
    ) =>
        new(
            organization.DemoExpiresAt
                ?? throw new InvalidOperationException("A demo organization has an expiry."),
            await DemoStory.PeopleAsync(db, organization, ct),
            await DemoStory.CountsAsync(db, ct)
        );
}

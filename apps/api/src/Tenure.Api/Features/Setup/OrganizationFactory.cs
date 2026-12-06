using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Setup;

/// <summary>
/// The one code path that creates an organization (05-architecture.md §3.4). Each call works in a
/// DI scope of its own, enters the new organization there and saves everything in one
/// transaction, so it also works inside a request that already carries an organization.
/// </summary>
public sealed class OrganizationFactory(IServiceScopeFactory scopes, TimeProvider clock)
    : IOrganizationFactory
{
    public const string SetupNote = "Organization created through first-run setup";
    public const string CreatedNote = "Organization created";

    public async Task<CreatedOrganization> CreateAsync(
        OrganizationProfile profile,
        NewOrganization input,
        CancellationToken ct
    )
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        if (input.IsFirstRunSetup)
        {
            // A second, concurrent submission waits here and then finds the first one's row (HOST-55).
            await services.GetRequiredService<RowLocks>().TakeSetupLockAsync(ct);
            if (await SetupAvailability.AnyRealOrganizationAsync(db, ct))
            {
                throw new DomainException(CommonErrors.NotFound);
            }
        }

        var created = profile switch
        {
            OrganizationProfile.Minimal => await CreateMinimalAsync(services, input, ct),
            OrganizationProfile.Demo => await CreateDemoAsync(services, input, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(profile), profile, null),
        };

        await transaction.CommitAsync(ct);
        return created;
    }

    public async Task DeleteDemoAsync(Guid organizationId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var organization = await db.Set<OrganizationRow>()
            .SingleOrDefaultAsync(o => o.Id == organizationId, ct);
        if (organization is null)
        {
            return;
        }

        if (!organization.IsDemo)
        {
            throw new InvalidOperationException("Only a demo organization can be deleted.");
        }

        // Every tenant-owned table cascades from its organization (03-data-model.md DM-7).
        db.Remove(organization);
        await db.SaveChangesAsync(ct);
    }

    private async Task<CreatedOrganization> CreateMinimalAsync(
        IServiceProvider services,
        NewOrganization input,
        CancellationToken ct
    )
    {
        var db = services.GetRequiredService<AppDbContext>();
        var now = clock.GetUtcNow();
        var organization = OrganizationRow.Real(
            Guid.CreateVersion7(),
            input.Name,
            input.TimeZone,
            input.Currency
        );
        db.Add(organization);
        using var entered = services.GetRequiredService<TenantContext>().Enter(organization.Id);

        var today = OrgClock.LocalDate(now, input.TimeZone);
        var company = new Company(ShortName(input.CompanyName), input.CompanyName);
        var admin = new Employee(
            Guid.CreateVersion7(),
            organization.TakeFirstEmployeeNumber(),
            input.AdminName,
            company.Id,
            today
        );
        db.AddRange(company, admin);
        db.Add(CreateAdminAccount(services, admin.Id, input, now));
        // Basic salary 0.00, paid by bank transfer (03-data-model.md DM-70).
        db.Add(new PayStructure(admin.Id));

        services
            .GetRequiredService<IActivityLog>()
            .Record(
                ActivityAction.Created,
                organization,
                input.IsFirstRunSetup ? SetupNote : CreatedNote
            );
        await db.SaveChangesAsync(ct);

        var context = new ProvisioningContext(organization.Id, company.Id, admin.Id, today);
        foreach (var step in services.GetServices<IProvisioningStep>().OrderBy(s => s.Order))
        {
            await step.RunAsync(context, ct);
        }

        await db.SaveChangesAsync(ct);
        return new CreatedOrganization(organization.Id, company.Id, admin.Id);
    }

    private async Task<CreatedOrganization> CreateDemoAsync(
        IServiceProvider services,
        NewOrganization input,
        CancellationToken ct
    )
    {
        var db = services.GetRequiredService<AppDbContext>();
        var endsAt = input.DemoEndsAt
            ?? throw new ArgumentException("A demo organization needs its end.", nameof(input));
        var (hrAdmin, teamLead, contributor) = (
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7()
        );
        var organization = OrganizationRow.Demo(
            Guid.CreateVersion7(),
            input.Name,
            input.TimeZone,
            input.Currency,
            endsAt,
            hrAdmin,
            teamLead,
            contributor,
            input.DemoStartKey
        );
        db.Add(organization);
        using var entered = services.GetRequiredService<TenantContext>().Enter(organization.Id);
        await db.SaveChangesAsync(ct);

        var today = OrgClock.LocalDate(clock.GetUtcNow(), input.TimeZone);
        var context = new DemoSeedContext(organization.Id, today, hrAdmin, teamLead, contributor);
        foreach (var seed in services.GetServices<IDemoSeed>().OrderBy(s => s.Order))
        {
            await seed.SeedAsync(context, ct);
        }

        await db.SaveChangesAsync(ct);
        return new CreatedOrganization(organization.Id, Guid.Empty, hrAdmin);
    }

    private static Account CreateAdminAccount(
        IServiceProvider services,
        Guid employeeId,
        NewOrganization input,
        DateTimeOffset now
    )
    {
        var account = new Account(
            employeeId,
            input.AdminEmail,
            AccountKind.Admin,
            hasCompensationPermission: true
        );
        if (input.AdminPassword is { } password)
        {
            var hasher = services.GetRequiredService<IPasswordHasher<Account>>();
            account.SetPasswordHash(hasher.HashPassword(account, password));
            account.Activate(now);
        }

        return account;
    }

    // companies.name holds 100 characters and the setup form's legal name up to 150 (DM-38,
    // HOST-56); the short name starts as the legal name, cut to fit.
    private static string ShortName(string legalName) =>
        legalName.Length <= Company.NameMaxLength
            ? legalName
            : legalName[..Company.NameMaxLength].TrimEnd();
}

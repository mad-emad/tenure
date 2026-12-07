using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Tests.Support;

/// <summary>A person a test made, with the password it can sign in with.</summary>
public sealed record TestPerson(
    Guid Id,
    string Name,
    string Email,
    string Password,
    TestOrganization Organization
)
{
    /// <summary>The same person after their password changed.</summary>
    public TestPerson WithPassword(string newPassword) =>
        new(Id, Name, Email, newPassword, Organization);
}

/// <summary>
/// One organization per test (07-testing.md TEST-14), made by the same factory as first-run setup
/// with the <c>Minimal</c> profile. Builders write through the application's own context, entered
/// in this organization; modules add their own builders as extension methods.
/// </summary>
public sealed class TestOrganization
{
    public const string Password = "correct horse battery";
    public const string TimeZone = "America/New_York";

    private TestOrganization(ApiFactory api, Guid id, Guid companyId)
    {
        Api = api;
        Id = id;
        CompanyId = companyId;
    }

    public ApiFactory Api { get; }

    public Guid Id { get; }

    public Guid CompanyId { get; }

    /// <summary>The first Admin, who holds the compensation permission.</summary>
    public TestPerson Admin { get; private set; } = null!;

    public DateOnly Today => OrgClock.LocalDate(Api.Clock.GetUtcNow(), TimeZone);

    public static async Task<TestOrganization> CreateAsync(ApiFactory api, CancellationToken ct)
    {
        var unique = Guid.NewGuid().ToString("N")[..12];
        var email = UniqueEmail("ada", unique);
        await using var scope = api.Services.CreateAsyncScope();
        var created = await scope
            .ServiceProvider.GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                OrganizationProfile.Minimal,
                new NewOrganization
                {
                    Name = $"Organization {unique}",
                    TimeZone = TimeZone,
                    Currency = "USD",
                    CompanyName = $"Company {unique}",
                    AdminName = "Ada Admin",
                    AdminEmail = email,
                    AdminPassword = Password,
                },
                ct
            );
        var organization = new TestOrganization(api, created.OrganizationId, created.CompanyId);
        organization.Admin = new TestPerson(
            created.AdminEmployeeId,
            "Ada Admin",
            email,
            Password,
            organization
        );
        return organization;
    }

    /// <summary>
    /// Adds an Active person with a password and the default pay structure every person has
    /// (03-data-model.md DM-70); the account kind and manager are optional. With
    /// <paramref name="activated"/> false the person is Invited and has no password, so
    /// <see cref="TestPerson.Password"/> does not sign them in.
    /// </summary>
    public async Task<TestPerson> AddPersonAsync(
        CancellationToken ct,
        string name = "Sam Staff",
        TestPerson? manager = null,
        bool admin = false,
        bool compensation = false,
        bool activated = true,
        DateOnly? joiningDate = null
    )
    {
        var email = UniqueEmail(
            name.Split(' ')[0].ToLowerInvariant(),
            Guid.NewGuid().ToString("N")[..12]
        );
        var id = Guid.CreateVersion7();
        await WriteAsync(
            async (services, db) =>
            {
                var number = await services
                    .GetRequiredService<RowLocks>()
                    .NextEmployeeNumberAsync(ct);
                var employee = new Employee(id, number, name, CompanyId, joiningDate ?? Today);
                if (manager is not null)
                {
                    employee.ReportTo(
                        await db.Set<Employee>().SingleAsync(e => e.Id == manager.Id, ct)
                    );
                }

                var account = new Account(
                    id,
                    email,
                    admin ? AccountKind.Admin : AccountKind.Employee,
                    compensation
                );
                // An Invited account has no password until it accepts its invitation (SEC-13).
                if (activated)
                {
                    var hasher = services.GetRequiredService<IPasswordHasher<Account>>();
                    account.SetPasswordHash(hasher.HashPassword(account, Password));
                    account.Activate(Api.Clock.GetUtcNow());
                }

                db.AddRange(employee, account, new PayStructure(id));
            },
            ct
        );
        return new TestPerson(id, name, email, Password, this);
    }

    /// <summary>Runs work in a new scope entered in this organization, then saves.</summary>
    public async Task WriteAsync(
        Func<IServiceProvider, AppDbContext, Task> work,
        CancellationToken ct
    )
    {
        await using var scope = Api.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        using var entered = services.GetRequiredService<TenantContext>().Enter(Id);
        var db = services.GetRequiredService<AppDbContext>();
        await work(services, db);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Reads through the filtered context of this organization, for effects with no endpoint.</summary>
    public async Task<T> ReadAsync<T>(Func<AppDbContext, Task<T>> read)
    {
        await using var scope = Api.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        using var entered = services.GetRequiredService<TenantContext>().Enter(Id);
        return await read(services.GetRequiredService<AppDbContext>());
    }

    // Unique across the run, because sign-in finds the account by email (TEST-11).
    private static string UniqueEmail(string local, string unique) =>
        $"{local}.{unique}@example.test";
}

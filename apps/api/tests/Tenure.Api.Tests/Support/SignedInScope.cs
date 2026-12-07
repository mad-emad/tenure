using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Tests.Support;

/// <summary>
/// A dependency-injection scope entered in a test organization with a person signed in, as
/// session validation leaves a request (04-security.md SEC-10), for tests of the platform
/// services (<c>Access</c>, the query helpers) that have no endpoint of their own.
/// </summary>
public sealed class SignedInScope : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;

    private SignedInScope(AsyncServiceScope scope) => _scope = scope;

    public IServiceProvider Services => _scope.ServiceProvider;

    public AppDbContext Db => Services.GetRequiredService<AppDbContext>();

    public static Task<SignedInScope> EnterAsync(
        TestPerson person,
        bool admin = false,
        bool compensation = false
    )
    {
        var organization = person.Organization;
        var scope = new SignedInScope(organization.Api.Services.CreateAsyncScope());
        scope.Services.GetRequiredService<TenantContext>().Enter(organization.Id);
        scope
            .Services.GetRequiredService<CurrentUser>()
            .SignIn(
                new SessionFacts(
                    person.Id,
                    person.Name,
                    person.Email,
                    admin,
                    compensation,
                    TestOrganization.TimeZone,
                    IsDemoOrganization: false,
                    DemoEndsAt: null
                )
            );
        return Task.FromResult(scope);
    }

    public ValueTask DisposeAsync() => _scope.DisposeAsync();
}

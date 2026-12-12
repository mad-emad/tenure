using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// A DI scope entered into one demo organization (04-security.md ISO-05): the organization that
/// demo start or start-over has just created, or the session's own organization for the switch,
/// the change budget and cleanup. The request's own scope may already be entered into another
/// organization (start-over), and a scope works in one organization only, so the Demo module
/// always works in a scope of its own. This is the only Demo file that enters an organization.
/// </summary>
public sealed class DemoScope(IServiceScopeFactory scopes)
{
    public async Task<AsyncServiceScope> EnterAsync(Guid organizationId)
    {
        var scope = scopes.CreateAsyncScope();
        try
        {
            scope.ServiceProvider.GetRequiredService<TenantContext>().Enter(organizationId);
            return scope;
        }
        catch
        {
            await scope.DisposeAsync();
            throw;
        }
    }
}

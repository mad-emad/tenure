namespace Tenure.Api.Common.Tenancy;

/// <summary>
/// The organization of the current DI scope (05-architecture.md §3.6, 04-security.md ISO-05).
/// Empty for an anonymous request, which makes every tenant query return nothing. It is entered
/// once per scope, only by the closed list of callers that the source test checks.
/// </summary>
public sealed class TenantContext
{
    public Guid? OrganizationId { get; private set; }

    public bool IsEntered => OrganizationId is not null;

    /// <summary>Enters one organization for the rest of this scope; throws when one is already entered.</summary>
    public IDisposable Enter(Guid organizationId)
    {
        if (OrganizationId is not null)
        {
            throw new InvalidOperationException(
                "The tenant context is already entered; a scope works in one organization only."
            );
        }

        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException("An organization id is required.", nameof(organizationId));
        }

        OrganizationId = organizationId;
        return new Scope();
    }

    // The scope object marks the entered region for readers; the context stays entered until the
    // DI scope ends, because a scope never works in a second organization (ISO-14).
    private sealed class Scope : IDisposable
    {
        public void Dispose() { }
    }
}

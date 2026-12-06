namespace Tenure.Api.Common.Contracts;

/// <summary>
/// The one code path that creates an organization (05-architecture.md §3.4), implemented by Setup.
/// It works in a DI scope of its own and saves everything in one transaction.
/// </summary>
public interface IOrganizationFactory
{
    public Task<CreatedOrganization> CreateAsync(
        OrganizationProfile profile,
        NewOrganization input,
        CancellationToken ct
    );

    /// <summary>Deletes a demo organization and every row in it by cascade; refuses any other.</summary>
    public Task DeleteDemoAsync(Guid organizationId, CancellationToken ct);
}

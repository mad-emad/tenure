namespace Tenure.Api.Common.Contracts;

/// <summary>What <see cref="IOrganizationFactory"/> creates (05-architecture.md §3.4).</summary>
public enum OrganizationProfile
{
    /// <summary>A real organization with its first company and first Admin: setup and every test.</summary>
    Minimal,

    /// <summary>A demo organization row only; the rest comes from the <see cref="IDemoSeed"/> classes.</summary>
    Demo,
}

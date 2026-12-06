namespace Tenure.Api.Common.Contracts;

/// <summary>
/// The input of <see cref="IOrganizationFactory.CreateAsync"/>. The first-Admin and company
/// members are used by the <see cref="OrganizationProfile.Minimal"/> profile, the demo members by
/// <see cref="OrganizationProfile.Demo"/>.
/// </summary>
public sealed record NewOrganization
{
    public required string Name { get; init; }

    /// <summary>An IANA time-zone id the runtime can resolve.</summary>
    public required string TimeZone { get; init; }

    /// <summary>An ISO 4217 code in upper case.</summary>
    public required string Currency { get; init; }

    public string CompanyName { get; init; } = "";

    public string AdminName { get; init; } = "";

    public string AdminEmail { get; init; } = "";

    /// <summary>The first Admin's password, or null for an Admin who is invited instead.</summary>
    public string? AdminPassword { get; init; }

    /// <summary>
    /// First-run setup: take the setup advisory lock and re-check that no real organization exists,
    /// inside the factory's transaction (04-security.md SEC-33, 08-self-hosting.md HOST-55).
    /// </summary>
    public bool IsFirstRunSetup { get; init; }

    public DateTimeOffset? DemoEndsAt { get; init; }

    public string? DemoStartKey { get; init; }
}

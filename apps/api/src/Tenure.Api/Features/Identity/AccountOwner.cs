namespace Tenure.Api.Features.Identity;

/// <summary>An account found before its organization was known.</summary>
public sealed record AccountOwner(Guid AccountId, Guid OrganizationId, bool IsDemo);

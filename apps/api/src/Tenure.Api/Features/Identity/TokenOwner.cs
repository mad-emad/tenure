namespace Tenure.Api.Features.Identity;

/// <summary>A token found by its hash before its organization was known.</summary>
public sealed record TokenOwner(Guid TokenId, Guid OrganizationId, bool IsDemo);

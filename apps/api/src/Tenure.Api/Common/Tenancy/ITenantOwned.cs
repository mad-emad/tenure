namespace Tenure.Api.Common.Tenancy;

/// <summary>
/// A row that belongs to one organization (04-security.md ISO-06). The query filter, the
/// organization foreign key with cascade, and the save interceptor apply to every implementation
/// by convention; no configuration writes them by hand.
/// </summary>
public interface ITenantOwned
{
    public Guid OrganizationId { get; }
}

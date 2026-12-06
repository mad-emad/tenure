namespace Tenure.Api.Features.Organization.Domain;

/// <summary>A board member's role, in the order the About page lists them (03-data-model.md DM-33, ORG-43).</summary>
public enum BoardMemberRole
{
    Chairman,
    ViceChairman,
    Ceo,
    GeneralManager,
    Member,
}

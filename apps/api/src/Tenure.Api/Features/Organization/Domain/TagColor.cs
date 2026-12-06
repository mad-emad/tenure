namespace Tenure.Api.Features.Organization.Domain;

/// <summary>
/// The eight named colours a person picks for a shift, a leave policy, an expense category or an
/// asset type (10-interface.md §2.4; 03-data-model.md DM-20). Shared by those modules.
/// </summary>
public enum TagColor
{
    Red,
    Orange,
    Amber,
    Emerald,
    Cyan,
    Blue,
    Violet,
    Pink,
}

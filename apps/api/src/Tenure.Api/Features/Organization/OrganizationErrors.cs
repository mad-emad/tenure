using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.Organization;

/// <summary>The Organization codes of the catalogue (05-architecture.md §3.5).</summary>
public static class OrganizationErrors
{
    public static readonly ErrorCode HierarchyCycle = ErrorCode.Rule(
        "organization.hierarchy_cycle",
        "A company cannot be its own parent, directly or through others."
    );

    public static readonly ErrorCode LastCompany = ErrorCode.Rule(
        "organization.last_company",
        "The organization needs at least one company."
    );

    public static readonly ErrorCode CurrencyInUse = ErrorCode.Conflict(
        "organization.currency_in_use",
        "The currency cannot change while amounts are recorded."
    );
}

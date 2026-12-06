namespace Tenure.Api.Common.Contracts;

/// <summary>The new organization a <see cref="IProvisioningStep"/> adds rows to.</summary>
public sealed record ProvisioningContext(
    Guid OrganizationId,
    Guid CompanyId,
    Guid AdminEmployeeId,
    DateOnly Today
);

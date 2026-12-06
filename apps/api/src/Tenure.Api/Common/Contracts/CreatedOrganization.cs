namespace Tenure.Api.Common.Contracts;

/// <summary>
/// The ids of what <see cref="IOrganizationFactory"/> created. For the demo profile the company is
/// empty and the admin is the demo HR Admin.
/// </summary>
public sealed record CreatedOrganization(Guid OrganizationId, Guid CompanyId, Guid AdminEmployeeId);

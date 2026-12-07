namespace Tenure.Api.Features.Organization.Domain;

/// <summary>The editable fields of a company (02-rules/organization.md ORG-10), cleaned and checked.</summary>
public sealed record CompanyDetails(
    string Name,
    string LegalName,
    string RegistrationNumber,
    Guid? ParentCompanyId,
    DateOnly? EstablishedOn,
    string BusinessType,
    string Sector,
    string BusinessDescription,
    string Country,
    string Region,
    string City,
    string Address,
    string PostalCode
);

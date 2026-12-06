using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Organization.Domain;

/// <summary>A legal company of the organization (03-data-model.md DM-38).</summary>
public sealed class Company : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int LegalNameMaxLength = 200;
    public const int RegistrationNumberMaxLength = 100;
    public const int ShortTextMaxLength = 100;
    public const int BusinessDescriptionMaxLength = 500;
    public const int AddressMaxLength = 200;
    public const int PostalCodeMaxLength = 20;

    private Company() { } // for EF Core

    public Company(string name, string legalName)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        LegalName = legalName;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string LegalName { get; private set; } = "";
    public string RegistrationNumber { get; private set; } = "";
    public Guid? ParentCompanyId { get; private set; }
    public DateOnly? EstablishedOn { get; private set; }
    public string BusinessType { get; private set; } = "";
    public string Sector { get; private set; } = "";
    public string BusinessDescription { get; private set; } = "";
    public string Country { get; private set; } = "";
    public string Region { get; private set; } = "";
    public string City { get; private set; } = "";
    public string Address { get; private set; } = "";
    public string PostalCode { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}

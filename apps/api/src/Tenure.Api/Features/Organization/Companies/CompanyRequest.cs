using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>
/// The fields of a company that adding and editing send (02-rules/organization.md ORG-10). One
/// record for both, because the full form page that sends them is one form (UI-45).
/// </summary>
public sealed record CompanyRequest
{
    [Required, StringLength(Company.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Company.LegalNameMaxLength)]
    public string? LegalName
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Company.RegistrationNumberMaxLength)]
    public string? RegistrationNumber
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public Guid? ParentCompanyId { get; init; }

    public DateOnly? EstablishedOn { get; init; }

    [StringLength(Company.ShortTextMaxLength)]
    public string? BusinessType
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Company.ShortTextMaxLength)]
    public string? Sector
    {
        get;
        init => field = TextInput.Clean(value);
    }

    /// <summary>The nature of the business: 0–100 characters (ORG-10).</summary>
    [StringLength(Company.ShortTextMaxLength)]
    public string? BusinessDescription
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Company.ShortTextMaxLength)]
    public string? Country
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Company.ShortTextMaxLength)]
    public string? Region
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Company.ShortTextMaxLength)]
    public string? City
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Company.AddressMaxLength)]
    public string? Address
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Company.PostalCodeMaxLength)]
    public string? PostalCode
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public CompanyDetails ToDetails() =>
        new(
            Name,
            LegalName ?? "",
            RegistrationNumber ?? "",
            ParentCompanyId,
            EstablishedOn,
            BusinessType ?? "",
            Sector ?? "",
            BusinessDescription ?? "",
            Country ?? "",
            Region ?? "",
            City ?? "",
            Address ?? "",
            PostalCode ?? ""
        );
}

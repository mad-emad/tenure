namespace Tenure.Api.Features.People.Domain;

/// <summary>A person's gender, when given; there is no default (03-data-model.md DM-40).</summary>
public enum Gender
{
    Female,
    Male,
    Other,
    PreferNotToSay,
}

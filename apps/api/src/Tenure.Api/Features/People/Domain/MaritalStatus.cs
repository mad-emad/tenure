namespace Tenure.Api.Features.People.Domain;

/// <summary>A person's marital status, when given (03-data-model.md DM-40).</summary>
public enum MaritalStatus
{
#pragma warning disable CA1720 // the stored value is fixed by 03-data-model.md DM-40
    Single,
#pragma warning restore CA1720
    Married,
    Divorced,
    Widowed,
    Other,
}

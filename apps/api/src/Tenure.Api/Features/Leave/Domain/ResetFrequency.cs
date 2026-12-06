namespace Tenure.Api.Features.Leave.Domain;

/// <summary>Whether unused days are dropped at the end of the calendar year (03-data-model.md DM-80).</summary>
public enum ResetFrequency
{
    Yearly,
    Never,
}

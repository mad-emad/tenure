namespace Tenure.Api.Features.Leave.Domain;

/// <summary>Whether a period's grant is given at its start or its end (03-data-model.md DM-80).</summary>
public enum GrantTiming
{
    StartOfPeriod,
    EndOfPeriod,
}

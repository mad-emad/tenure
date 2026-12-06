namespace Tenure.Api.Features.Compensation.Domain;

/// <summary>Whether a component is added to net pay, subtracted, or only shown (03-data-model.md DM-71).</summary>
public enum SalaryComponentKind
{
    Earning,
    Deduction,
    Benefit,
}

using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Compensation.Domain;

/// <summary>
/// A component in one person's pay structure, as a flat amount or a share of basic salary
/// (03-data-model.md DM-72).
/// </summary>
public sealed class PayStructureComponent : ITenantOwned, IAudited
{
    private PayStructureComponent() { } // for EF Core

    private PayStructureComponent(
        Guid employeeId,
        Guid salaryComponentId,
        ComponentCalculation calculation,
        decimal? amount,
        decimal? percentage
    )
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        SalaryComponentId = salaryComponentId;
        Calculation = calculation;
        Amount = amount;
        Percentage = percentage;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor

    /// <summary>The pay structure's key, which is its employee's id.</summary>
    public Guid EmployeeId { get; private set; }

    public Guid SalaryComponentId { get; private set; }
    public ComponentCalculation Calculation { get; private set; }
    public decimal? Amount { get; private set; }
    public decimal? Percentage { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Changes the calculation of this assignment; the component stays the same (COMP-11).</summary>
    public void Change(ComponentCalculation calculation, decimal? amount, decimal? percentage)
    {
        Calculation = calculation;
        Amount = calculation == ComponentCalculation.Flat ? amount : null;
        Percentage = calculation == ComponentCalculation.Percentage ? percentage : null;
    }

    public static PayStructureComponent Flat(
        Guid employeeId,
        Guid salaryComponentId,
        decimal amount
    ) => new(employeeId, salaryComponentId, ComponentCalculation.Flat, amount, null);

    public static PayStructureComponent OfBasicSalary(
        Guid employeeId,
        Guid salaryComponentId,
        decimal percentage
    ) => new(employeeId, salaryComponentId, ComponentCalculation.Percentage, null, percentage);
}

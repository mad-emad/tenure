using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Compensation.Domain;

/// <summary>
/// One person's basic pay, exactly one per employee and created with them; its key is the
/// employee's id (03-data-model.md DM-6, DM-70).
/// </summary>
public sealed class PayStructure : ITenantOwned, IAudited
{
    private PayStructure() { } // for EF Core

    /// <summary>The defaults of a new person: basic salary 0.00, paid by bank transfer.</summary>
    public PayStructure(Guid employeeId)
    {
        EmployeeId = employeeId;
    }

    public Guid EmployeeId { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor

    /// <summary>Monthly basic salary in the organization's currency.</summary>
    public decimal BasicSalary { get; private set; }

    public PaymentMethod PaymentMethod { get; private set; } = PaymentMethod.BankTransfer;

    /// <summary>Sets the monthly basic salary: the roster's in the demo, the offer's on "Hire" (PPL-31).</summary>
    public void SetBasicSalary(decimal basicSalary) => BasicSalary = basicSalary;

    /// <summary>A holder sets the basic salary and payment method (COMP-12); applies at once (COMP-13).</summary>
    public void Change(decimal basicSalary, PaymentMethod paymentMethod)
    {
        BasicSalary = basicSalary;
        PaymentMethod = paymentMethod;
    }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}

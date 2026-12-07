using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Compensation.Domain;

/// <summary>A named earning, deduction or benefit the organization uses (03-data-model.md DM-71).</summary>
public sealed class SalaryComponent : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private SalaryComponent() { } // for EF Core

    public SalaryComponent(string name, string description, SalaryComponentKind kind)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Description = description;
        Kind = kind;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public SalaryComponentKind Kind { get; private set; }

    /// <summary>An inactive component cannot be newly assigned.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Edits the component; the handler refuses a kind change while it is assigned (COMP-03).</summary>
    public void Change(string name, string description, SalaryComponentKind kind, bool isActive)
    {
        Name = name;
        Description = description;
        Kind = kind;
        IsActive = isActive;
    }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}

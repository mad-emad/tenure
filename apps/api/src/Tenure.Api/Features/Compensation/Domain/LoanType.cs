using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Compensation.Domain;

/// <summary>A kind of loan the organization offers (03-data-model.md DM-73).</summary>
public sealed class LoanType : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private LoanType() { } // for EF Core

    public LoanType(string name, string description)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Description = description;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    /// <summary>An inactive type cannot be chosen for a new loan.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Edits the type; switching it off leaves existing loans alone (LOAN-02).</summary>
    public void Change(string name, string description, bool isActive)
    {
        Name = name;
        Description = description;
        IsActive = isActive;
    }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}

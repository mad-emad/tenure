using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Organization.Domain;

/// <summary>A department of the organization, shared by all its companies (03-data-model.md DM-39).</summary>
public sealed class Department : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private Department() { } // for EF Core

    public Department(string name, string? description)
    {
        Id = Guid.CreateVersion7();
        Change(name, description);
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Sets the editable fields; the handler trims them and checks the name is free.</summary>
    public void Change(string name, string? description)
    {
        Name = name;
        Description = description ?? "";
    }
}

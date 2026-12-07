using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>A named list of public holidays with a pay multiplier (03-data-model.md DM-66).</summary>
public sealed class HolidaySet : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const decimal MinPayMultiplier = 1m;
    public const decimal MaxPayMultiplier = 10m;

    private HolidaySet() { } // for EF Core

    public HolidaySet(string name, string description, decimal payMultiplier)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Description = description;
        PayMultiplier = payMultiplier;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    /// <summary>Shown beside hours worked on a holiday; never applied to stored hours.</summary>
    public decimal PayMultiplier { get; private set; } = MinPayMultiplier;

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Sets the editable fields; the handler validates them (SHF-30).</summary>
    public void Change(string name, string? description, decimal payMultiplier)
    {
        Name = name;
        Description = description ?? "";
        PayMultiplier = payMultiplier;
    }
}

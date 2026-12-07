using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Expenses.Domain;

/// <summary>A kind of expense, with its own custom fields (03-data-model.md DM-86).</summary>
public sealed class ExpenseCategory : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const int IconMaxLength = 50;

    private ExpenseCategory() { } // for EF Core

    public ExpenseCategory(string name, string description)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Description = description;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    /// <summary>A name from the fixed icon list of 10-interface.md, or empty.</summary>
    public string Icon { get; private set; } = "";

    public TagColor Color { get; private set; } = TagColor.Blue;

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Sets the title, description, icon and colour (EXP-01).</summary>
    public void Change(string name, string description, string icon, TagColor color)
    {
        Name = name;
        Description = description;
        Icon = icon;
        Color = color;
    }
}

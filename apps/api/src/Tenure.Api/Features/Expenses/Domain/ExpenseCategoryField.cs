using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Expenses.Domain;

/// <summary>A custom field that items of a category carry (03-data-model.md DM-87).</summary>
public sealed class ExpenseCategoryField : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;

    private ExpenseCategoryField() { } // for EF Core

    public ExpenseCategoryField(
        Guid expenseCategoryId,
        string name,
        CustomFieldType fieldType,
        bool isMandatory,
        int position
    )
    {
        Id = Guid.CreateVersion7();
        ExpenseCategoryId = expenseCategoryId;
        Name = name;
        FieldType = fieldType;
        IsMandatory = isMandatory;
        Position = position;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid ExpenseCategoryId { get; private set; }
    public string Name { get; private set; } = "";
    public CustomFieldType FieldType { get; private set; }
    public bool IsMandatory { get; private set; }

    /// <summary>Display order.</summary>
    public int Position { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>
    /// Renaming, reordering and the mandatory flag are always allowed; the type only while the
    /// field has no value, which the handler checks (X-72).
    /// </summary>
    public void Change(string name, CustomFieldType fieldType, bool isMandatory, int position)
    {
        Name = name;
        FieldType = fieldType;
        IsMandatory = isMandatory;
        Position = position;
    }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseCategories;

/// <summary>
/// A category as creating and editing take it: its fields and its whole list of custom fields in
/// display order (02-rules/expenses.md EXP-01, EXP-02; cross-cutting.md X-70 to X-72).
/// </summary>
public sealed record ExpenseCategoryRequest
{
    public sealed record FieldInput
    {
        /// <summary>An existing field of this category; empty for a new one.</summary>
        public Guid? FieldId { get; init; }

        [Required, StringLength(ExpenseCategoryField.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required]
        public required CustomFieldType? FieldType { get; init; }

        public bool IsMandatory { get; init; }
    }

    [Required, StringLength(ExpenseCategory.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(ExpenseCategory.DescriptionMaxLength)]
    public string? Description
    {
        get;
        init => field = TextInput.Clean(value);
    }

    /// <summary>A name from the fixed icon list, or empty.</summary>
    [StringLength(ExpenseCategory.IconMaxLength)]
    public string? Icon
    {
        get;
        init => field = TextInput.Clean(value);
    }

    /// <summary>One of the eight tag colours; blue when left out (10-interface.md §2.4).</summary>
    public TagColor? Color { get; init; }

    [MaxLength(ExpensesRules.MaxFields)]
    public IReadOnlyList<FieldInput>? Fields { get; init; }

    /// <summary>The icon is on the list and each field name and id is used once, as field errors (400).</summary>
    public void Validate()
    {
        if (!string.IsNullOrEmpty(Icon) && !ExpensesRules.Icons.Contains(Icon))
        {
            throw new InvalidRequestException("icon", "Choose an icon from the list.");
        }

        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenIds = new HashSet<Guid>();
        var fields = Fields ?? [];
        for (var i = 0; i < fields.Count; i++)
        {
            if (fields[i].FieldId is { } id && !seenIds.Add(id))
            {
                throw new InvalidRequestException(
                    $"fields[{i}].fieldId",
                    "This field is listed more than once."
                );
            }

            if (!seenNames.Add(fields[i].Name))
            {
                throw new InvalidRequestException(
                    $"fields[{i}].name",
                    "Another field of this category has this name."
                );
            }
        }
    }

    /// <summary>
    /// Applies the fields and the whole field list (added, changed, removed) in the current unit
    /// of work; returns the audit changes. A removed field, or a type change, is refused while any
    /// item has a value for it (X-72).
    /// </summary>
    internal async Task<List<FieldChange>> ApplyAsync(
        AppDbContext db,
        ExpenseCategory category,
        bool isNew,
        CancellationToken ct
    )
    {
        List<FieldChange> changes = [];
        var description = Description ?? "";
        var icon = Icon ?? "";
        var color = Color ?? TagColor.Blue;
        if (!isNew)
        {
            Compare(changes, "name", category.Name, Name);
            Compare(changes, "description", category.Description, description);
            Compare(changes, "icon", category.Icon, icon);
            Compare(changes, "color", category.Color.ToString(), color.ToString());
        }

        await ApplyFieldsAsync(db, category, isNew, changes, ct);
        category.Change(Name, description, icon, color);
        return changes;
    }

    private async Task ApplyFieldsAsync(
        AppDbContext db,
        ExpenseCategory category,
        bool isNew,
        List<FieldChange> changes,
        CancellationToken ct
    )
    {
        var existing = isNew
            ? []
            : await db.Set<ExpenseCategoryField>()
                .Where(f => f.ExpenseCategoryId == category.Id)
                .ToListAsync(ct);
        var inputs = Fields ?? [];
        var kept = inputs
            .Where(i => i.FieldId is not null)
            .Select(i => i.FieldId!.Value)
            .ToHashSet();
        var removed = existing.Where(f => !kept.Contains(f.Id)).ToList();
        var used = await UsedFieldsAsync(db, [.. existing.Select(f => f.Id)], ct);

        var inUse = removed.Sum(f => used.GetValueOrDefault(f.Id));
        if (inUse > 0)
        {
            throw DomainException.InUse(EntityReferences.Of(("ExpenseItemFieldValue", inUse)));
        }

        var originalNames = existing.ToDictionary(field => field.Id, field => field.Name);
        await StageReusedNamesAsync(db, inputs, existing, ct);
        db.RemoveRange(removed);
        var (added, edited) = ApplyFieldInputs(
            db,
            category.Id,
            inputs,
            existing,
            used,
            originalNames
        );
        RecordFieldChanges(changes, isNew, added, removed, edited, originalNames);
    }

    private static async Task StageReusedNamesAsync(
        AppDbContext db,
        IReadOnlyList<FieldInput> inputs,
        List<ExpenseCategoryField> existing,
        CancellationToken ct
    )
    {
        var destinations = inputs.ToDictionary(
            input => input.Name,
            StringComparer.OrdinalIgnoreCase
        );
        var displaced = existing.FindAll(field =>
            destinations.TryGetValue(field.Name, out var destination)
            && destination.FieldId != field.Id
        );
        if (displaced.Count == 0)
        {
            return;
        }

        // Release reused names first so the unique index can accept a swap or longer cycle.
        var reserved = new HashSet<string>(destinations.Keys, StringComparer.OrdinalIgnoreCase);
        reserved.UnionWith(existing.Select(field => field.Name));
        foreach (var field in displaced)
        {
            string temporary;
            do
            {
                temporary = $"temporary-{Guid.NewGuid():N}";
            } while (!reserved.Add(temporary));

            field.Change(temporary, field.FieldType, field.IsMandatory, field.Position);
        }

        await db.SaveChangesAsync(ct);
    }

    private static (List<string> Added, List<(string From, string To)> Edited) ApplyFieldInputs(
        AppDbContext db,
        Guid categoryId,
        IReadOnlyList<FieldInput> inputs,
        List<ExpenseCategoryField> existing,
        Dictionary<Guid, int> used,
        Dictionary<Guid, string> originalNames
    )
    {
        List<string> added = [];
        List<(string From, string To)> edited = [];
        for (var position = 0; position < inputs.Count; position++)
        {
            var input = inputs[position];
            var type = input.FieldType!.Value;
            if (input.FieldId is not { } fieldId)
            {
                db.Add(
                    new ExpenseCategoryField(
                        categoryId,
                        input.Name,
                        type,
                        input.IsMandatory,
                        position
                    )
                );
                added.Add(input.Name);
                continue;
            }

            var field = existing.Find(f => f.Id == fieldId)
                ?? throw new InvalidRequestException(
                    $"fields[{position}].fieldId",
                    "This field is not part of the category."
                );
            if (field.FieldType != type && used.GetValueOrDefault(field.Id) > 0)
            {
                throw DomainException.InUse(
                    EntityReferences.Of(("ExpenseItemFieldValue", used[field.Id]))
                );
            }

            if (
                !string.Equals(field.Name, input.Name, StringComparison.Ordinal)
                || field.FieldType != type
                || field.IsMandatory != input.IsMandatory
                || field.Position != position
            )
            {
                edited.Add((originalNames[field.Id], input.Name));
                field.Change(input.Name, type, input.IsMandatory, position);
            }
        }

        return (added, edited);
    }

    private static void RecordFieldChanges(
        List<FieldChange> changes,
        bool isNew,
        List<string> added,
        List<ExpenseCategoryField> removed,
        List<(string From, string To)> edited,
        Dictionary<Guid, string> originalNames
    )
    {
        if (added.Count > 0 && !isNew)
        {
            changes.Add(new FieldChange("fieldsAdded", null, string.Join(", ", added)));
        }

        if (removed.Count > 0)
        {
            changes.Add(
                new FieldChange(
                    "fieldsRemoved",
                    string.Join(", ", removed.Select(f => originalNames[f.Id])),
                    null
                )
            );
        }

        if (edited.Count > 0)
        {
            changes.Add(
                new FieldChange(
                    "fieldsChanged",
                    string.Join(", ", edited.Select(field => field.From)),
                    string.Join(", ", edited.Select(field => field.To))
                )
            );
        }
    }

    private static async Task<Dictionary<Guid, int>> UsedFieldsAsync(
        AppDbContext db,
        List<Guid> fieldIds,
        CancellationToken ct
    ) =>
        fieldIds.Count == 0
            ? []
            : await db.Set<ExpenseItemFieldValue>()
                .Where(v => fieldIds.Contains(v.ExpenseCategoryFieldId))
                .GroupBy(v => v.ExpenseCategoryFieldId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.Key, g => g.Count, ct);

    private static void Compare(List<FieldChange> changes, string field, string from, string to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }
}

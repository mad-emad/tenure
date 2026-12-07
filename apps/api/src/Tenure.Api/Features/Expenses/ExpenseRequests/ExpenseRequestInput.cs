using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// A request as filing and editing take it: its title and its whole item list
/// (02-rules/expenses.md EXP-11, EXP-12, EXP-14). Receipts are added to a saved item through
/// their own endpoint, because one upload is one body (04-security.md SEC-44).
/// </summary>
public sealed record ExpenseRequestInput
{
    public sealed record ValueInput
    {
        [Required]
        public required Guid? FieldId { get; init; }

        [StringLength(ExpensesRules.FieldValueMaxLength)]
        public string? Value
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public sealed record ItemInput
    {
        /// <summary>An item of this request when editing; empty for a new item.</summary>
        public Guid? ItemId { get; init; }

        [Required]
        public required Guid? CategoryId { get; init; }

        [Required, StringLength(ExpenseItem.TitleMaxLength)]
        public required string Title
        {
            get;
            init => field = TextInput.Clean(value);
        }

        /// <summary>The date of the expense, no later than today (X-02).</summary>
        [Required]
        public required DateOnly? SpentOn { get; init; }

        /// <summary>Greater than 0, at most 9,999,999,999.99, two decimals (X-12).</summary>
        [Required]
        public required decimal? Amount { get; init; }

        [StringLength(ExpenseItem.BillNumberMaxLength)]
        public string? BillNumber
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(ExpenseItem.DetailsMaxLength)]
        public string? Details
        {
            get;
            init => field = TextInput.Clean(value);
        }

        /// <summary>Values for the category's custom fields (X-71).</summary>
        [MaxLength(ExpensesRules.MaxFields)]
        public IReadOnlyList<ValueInput>? Values { get; init; }
    }

    [Required, StringLength(ExpenseRequest.TitleMaxLength)]
    public required string Title
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [Required, MinLength(1), MaxLength(ExpensesRules.MaxItems)]
    public required IReadOnlyList<ItemInput> Items { get; init; }

    /// <summary>
    /// Checks every item and writes the whole list in the current unit of work: new items added,
    /// listed items changed, unlisted items removed with their values and receipts (EXP-12,
    /// EXP-14, X-71, DM-111). Returns the audit changes; the caller saves.
    /// </summary>
    internal async Task<List<FieldChange>> ApplyAsync(
        AppDbContext db,
        FileUploads uploads,
        ExpenseRequest request,
        bool isNew,
        DateOnly today,
        CancellationToken ct
    )
    {
        var existing = isNew
            ? []
            : await db.Set<ExpenseItem>()
                .Where(i => i.ExpenseRequestId == request.Id)
                .ToListAsync(ct);
        var fields = await CheckAsync(db, existing, today, ct);
        var values = isNew
            ? []
            : await db.Set<ExpenseItemFieldValue>()
                .Where(v => existing.Select(i => i.Id).Contains(v.ExpenseItemId))
                .ToListAsync(ct);

        var removed = await RemoveMissingItemsAsync(db, uploads, existing, values, ct);
        var (added, changed) = ApplyItems(db, request.Id, existing, values, fields);
        return BuildChanges(request, isNew, added, removed, changed);
    }

    private async Task<List<ExpenseItem>> RemoveMissingItemsAsync(
        AppDbContext db,
        FileUploads uploads,
        List<ExpenseItem> existing,
        List<ExpenseItemFieldValue> values,
        CancellationToken ct
    )
    {
        var kept = Items.Where(i => i.ItemId is not null).Select(i => i.ItemId!.Value).ToHashSet();
        var removed = existing.Where(i => !kept.Contains(i.Id)).ToList();
        await uploads.DeleteForOwnersAsync(
            FileOwnerKind.ExpenseItemAttachment,
            [.. removed.Select(i => i.Id)],
            ct
        );
        db.RemoveRange(values.Where(v => removed.Any(i => i.Id == v.ExpenseItemId)));
        db.RemoveRange(removed);
        return removed;
    }

    private (List<string> Added, List<string> Changed) ApplyItems(
        AppDbContext db,
        Guid requestId,
        List<ExpenseItem> existing,
        List<ExpenseItemFieldValue> values,
        List<IReadOnlyDictionary<Guid, string>> fields
    )
    {
        List<string> added = [];
        List<string> changed = [];
        for (var index = 0; index < Items.Count; index++)
        {
            var input = Items[index];
            var checkedValues = fields[index];
            var item = input.ItemId is { } id ? existing.Single(i => i.Id == id) : null;
            if (item is null)
            {
                item = new ExpenseItem(
                    requestId,
                    input.CategoryId!.Value,
                    input.Title,
                    input.SpentOn!.Value,
                    input.Amount!.Value
                );
                db.Add(item);
                added.Add(input.Title);
            }
            else if (IsChanged(item, input, checkedValues, values))
            {
                changed.Add(input.Title);
            }

            item.Change(
                input.CategoryId!.Value,
                input.Title,
                input.SpentOn!.Value,
                input.Amount!.Value,
                input.BillNumber ?? "",
                input.Details ?? ""
            );
            ApplyValues(db, item.Id, checkedValues, values);
        }

        return (added, changed);
    }

    private List<FieldChange> BuildChanges(
        ExpenseRequest request,
        bool isNew,
        List<string> added,
        List<ExpenseItem> removed,
        List<string> changed
    )
    {
        List<FieldChange> changes = [];
        if (!isNew)
        {
            if (!string.Equals(request.Title, Title, StringComparison.Ordinal))
            {
                changes.Add(new FieldChange("title", request.Title, Title));
            }

            AddList(changes, "itemsAdded", added);
            AddList(changes, "itemsRemoved", [.. removed.Select(i => i.Title)]);
            AddList(changes, "itemsChanged", changed);
        }

        return changes;
    }

    private async Task<List<IReadOnlyDictionary<Guid, string>>> CheckAsync(
        AppDbContext db,
        List<ExpenseItem> existing,
        DateOnly today,
        CancellationToken ct
    )
    {
        CheckItemBasics(existing, today);
        var categoryIds = await CheckCategoriesAsync(db, ct);
        return await CheckFieldValuesAsync(db, categoryIds, ct);
    }

    private void CheckItemBasics(List<ExpenseItem> existing, DateOnly today)
    {
        var seen = new HashSet<Guid>();
        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            if (item.ItemId is { } id && (existing.TrueForAll(e => e.Id != id) || !seen.Add(id)))
            {
                throw new InvalidRequestException(
                    $"items[{i}].itemId",
                    "This item is not part of the request."
                );
            }

            if (ExpensesRules.AmountProblem(item.Amount!.Value) is { } problem)
            {
                throw new InvalidRequestException($"items[{i}].amount", problem);
            }

            if (item.SpentOn!.Value > today)
            {
                throw new InvalidRequestException(
                    $"items[{i}].spentOn",
                    "The expense date cannot be in the future."
                );
            }
        }
    }

    private async Task<List<Guid>> CheckCategoriesAsync(AppDbContext db, CancellationToken ct)
    {
        var categoryIds = Items.Select(i => i.CategoryId!.Value).Distinct().ToList();
        var found = await db.Set<ExpenseCategory>()
            .Where(c => categoryIds.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync(ct);
        for (var i = 0; i < Items.Count; i++)
        {
            if (!found.Contains(Items[i].CategoryId!.Value))
            {
                throw DomainException.InvalidReference($"items[{i}].categoryId");
            }
        }

        return categoryIds;
    }

    private async Task<List<IReadOnlyDictionary<Guid, string>>> CheckFieldValuesAsync(
        AppDbContext db,
        List<Guid> categoryIds,
        CancellationToken ct
    )
    {
        var definitions = (
            await db.Set<ExpenseCategoryField>()
                .AsNoTracking()
                .Where(f => categoryIds.Contains(f.ExpenseCategoryId))
                .OrderBy(f => f.Position)
                .ToListAsync(ct)
        ).ToLookup(f => f.ExpenseCategoryId);

        List<IReadOnlyDictionary<Guid, string>> checkedValues = [];
        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            var (values, problems) = ExpensesRules.CheckFieldValues(
                [
                    .. definitions[item.CategoryId!.Value]
                        .Select(f => new ExpensesRules.FieldDefinition(
                            f.Id,
                            f.Name,
                            f.FieldType,
                            f.IsMandatory
                        )),
                ],
                [
                    .. (item.Values ?? []).Select(v => new ExpensesRules.FieldInput(
                        v.FieldId,
                        v.Value
                    )),
                ]
            );
            if (problems.Count > 0)
            {
                var first = problems[0];
                throw new InvalidRequestException(
                    first.Index < 0
                        ? $"items[{i}].values"
                        : $"items[{i}].values[{first.Index}].{first.Member}",
                    first.Message
                );
            }

            checkedValues.Add(values);
        }

        return checkedValues;
    }

    private static bool IsChanged(
        ExpenseItem item,
        ItemInput input,
        IReadOnlyDictionary<Guid, string> wanted,
        List<ExpenseItemFieldValue> stored
    )
    {
        var current = stored
            .Where(v => v.ExpenseItemId == item.Id)
            .ToDictionary(v => v.ExpenseCategoryFieldId, v => v.Value);
        return item.ExpenseCategoryId != input.CategoryId
            || !string.Equals(item.Title, input.Title, StringComparison.Ordinal)
            || item.SpentOn != input.SpentOn
            || item.Amount != input.Amount
            || !string.Equals(item.BillNumber, input.BillNumber ?? "", StringComparison.Ordinal)
            || !string.Equals(item.Details, input.Details ?? "", StringComparison.Ordinal)
            || current.Count != wanted.Count
            || current.Any(c =>
                !wanted.TryGetValue(c.Key, out var value)
                || !string.Equals(value, c.Value, StringComparison.Ordinal)
            );
    }

    private static void ApplyValues(
        AppDbContext db,
        Guid itemId,
        IReadOnlyDictionary<Guid, string> wanted,
        List<ExpenseItemFieldValue> stored
    )
    {
        var current = stored.Where(v => v.ExpenseItemId == itemId).ToList();
        foreach (var value in current)
        {
            if (wanted.TryGetValue(value.ExpenseCategoryFieldId, out var text))
            {
                value.Change(text);
            }
            else
            {
                db.Remove(value);
            }
        }

        foreach (var (fieldId, text) in wanted)
        {
            if (current.TrueForAll(v => v.ExpenseCategoryFieldId != fieldId))
            {
                db.Add(new ExpenseItemFieldValue(itemId, fieldId, text));
            }
        }
    }

    private static void AddList(List<FieldChange> changes, string field, List<string> titles)
    {
        if (titles.Count > 0)
        {
            changes.Add(new FieldChange(field, null, string.Join("; ", titles)));
        }
    }
}

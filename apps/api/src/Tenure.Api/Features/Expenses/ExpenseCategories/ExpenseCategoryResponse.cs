using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseCategories;

/// <summary>One custom field of a category, in display order (X-70).</summary>
public sealed record ExpenseFieldResponse(
    Guid Id,
    string Name,
    CustomFieldType FieldType,
    bool IsMandatory,
    int Position
);

/// <summary>One category with its fields, as reading, creating and editing return it (EXP-01, EXP-02).</summary>
public sealed record ExpenseCategoryResponse(
    Guid Id,
    string Name,
    string Description,
    string Icon,
    TagColor Color,
    IReadOnlyList<ExpenseFieldResponse> Fields
)
{
    public static async Task<ExpenseCategoryResponse> LoadAsync(
        AppDbContext db,
        ExpenseCategory category,
        CancellationToken ct
    ) =>
        new(
            category.Id,
            category.Name,
            category.Description,
            category.Icon,
            category.Color,
            (await FieldsAsync(db, [category.Id], ct)).GetValueOrDefault(category.Id, [])
        );

    /// <summary>The fields of each category, in display order.</summary>
    public static async Task<
        IReadOnlyDictionary<Guid, IReadOnlyList<ExpenseFieldResponse>>
    > FieldsAsync(AppDbContext db, IReadOnlyCollection<Guid> categoryIds, CancellationToken ct)
    {
        var fields = await db.Set<ExpenseCategoryField>()
            .AsNoTracking()
            .Where(f => categoryIds.Contains(f.ExpenseCategoryId))
            .OrderBy(f => f.Position)
            .ThenBy(f => f.Id)
            .ToListAsync(ct);
        return fields
            .GroupBy(f => f.ExpenseCategoryId)
            .ToDictionary(
                g => g.Key,
                g =>
                    (IReadOnlyList<ExpenseFieldResponse>)
                        [
                            .. g.Select(f => new ExpenseFieldResponse(
                                f.Id,
                                f.Name,
                                f.FieldType,
                                f.IsMandatory,
                                f.Position
                            )),
                        ]
            );
    }
}

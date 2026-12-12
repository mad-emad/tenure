using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Documents.DocumentTypes;

/// <summary>
/// Document type payload for creating and editing, including its ordered custom field list
/// (02-rules/documents.md DOC-02, DOC-03; cross-cutting.md X-70 to X-72).
/// </summary>
public sealed record DocumentTypeRequest
{
    public sealed record FieldInput
    {
        /// <summary>An existing field of this document type; null for a new field.</summary>
        public Guid? DocumentTypeFieldId { get; init; }

        [Required, StringLength(DocumentTypeField.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required]
        public required CustomFieldType? FieldType { get; init; }

        public bool IsMandatory { get; init; }
    }

    [Required]
    public required Guid DocumentFolderId { get; init; }

    [Required, StringLength(DocumentType.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(DocumentType.DescriptionMaxLength)]
    public string? Description
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public bool IsMandatory { get; init; }
    public bool RequiresFile { get; init; } = true;
    public bool RequiresVerification { get; init; } = true;
    public bool HasExpiry { get; init; }

    [MaxLength(DocumentsRules.MaxFields)]
    public IReadOnlyList<FieldInput>? Fields { get; init; }

    /// <summary>Ensures every custom field id and name appears at most once (400).</summary>
    public void Validate()
    {
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenIds = new HashSet<Guid>();
        var fields = Fields ?? [];
        for (var i = 0; i < fields.Count; i++)
        {
            if (fields[i].DocumentTypeFieldId is { } id && !seenIds.Add(id))
            {
                throw new InvalidRequestException(
                    $"fields[{i}].documentTypeFieldId",
                    "This field is listed more than once."
                );
            }

            if (!seenNames.Add(fields[i].Name))
            {
                throw new InvalidRequestException(
                    $"fields[{i}].name",
                    "Another field of this document type has this name."
                );
            }
        }
    }

    internal async Task<List<FieldChange>> ApplyAsync(
        AppDbContext db,
        DocumentType type,
        DocumentFolder folder,
        bool isNew,
        CancellationToken ct
    )
    {
        List<FieldChange> changes = [];
        var description = Description ?? "";
        if (!isNew)
        {
            RecordScalarChanges(changes, type, description);
        }

        await ApplyFieldsAsync(db, type, isNew, changes, ct);
        type.Change(
            folder,
            Name,
            description,
            IsMandatory,
            RequiresFile,
            RequiresVerification,
            HasExpiry
        );
        return changes;
    }

    private void RecordScalarChanges(
        List<FieldChange> changes,
        DocumentType type,
        string description
    )
    {
        Compare(
            changes,
            "documentFolderId",
            type.DocumentFolderId.ToString(),
            DocumentFolderId.ToString()
        );
        Compare(changes, "name", type.Name, Name);
        Compare(changes, "description", type.Description, description);
        Compare(changes, "isMandatory", type.IsMandatory.ToString(), IsMandatory.ToString());
        Compare(changes, "requiresFile", type.RequiresFile.ToString(), RequiresFile.ToString());
        Compare(
            changes,
            "requiresVerification",
            type.RequiresVerification.ToString(),
            RequiresVerification.ToString()
        );
        Compare(changes, "hasExpiry", type.HasExpiry.ToString(), HasExpiry.ToString());
    }

    private async Task ApplyFieldsAsync(
        AppDbContext db,
        DocumentType type,
        bool isNew,
        List<FieldChange> changes,
        CancellationToken ct
    )
    {
        var existing = isNew
            ? []
            : await db.Set<DocumentTypeField>()
                .Where(f => f.DocumentTypeId == type.Id)
                .ToListAsync(ct);
        var inputs = Fields ?? [];
        var kept = inputs
            .Where(i => i.DocumentTypeFieldId is not null)
            .Select(i => i.DocumentTypeFieldId!.Value)
            .ToHashSet();
        var removed = existing.Where(f => !kept.Contains(f.Id)).ToList();
        var used = await UsedFieldsAsync(db, [.. existing.Select(f => f.Id)], ct);

        var inUse = removed.Sum(f => used.GetValueOrDefault(f.Id));
        if (inUse > 0)
        {
            throw DomainException.InUse(
                EntityReferences.Of((nameof(EmployeeDocumentFieldValue), inUse))
            );
        }

        var originalNames = existing.ToDictionary(f => f.Id, f => f.Name);
        await StageReusedNamesAsync(db, inputs, existing, ct);
        db.RemoveRange(removed);
        var (added, edited) = ApplyFieldInputs(db, type.Id, inputs, existing, used, originalNames);
        RecordFieldChanges(changes, isNew, added, removed, edited, originalNames);
    }

    private static async Task StageReusedNamesAsync(
        AppDbContext db,
        IReadOnlyList<FieldInput> inputs,
        List<DocumentTypeField> existing,
        CancellationToken ct
    )
    {
        var destinations = inputs.ToDictionary(i => i.Name, StringComparer.OrdinalIgnoreCase);
        var displaced = existing.FindAll(field =>
            destinations.TryGetValue(field.Name, out var destination)
            && destination.DocumentTypeFieldId != field.Id
        );
        if (displaced.Count == 0)
        {
            return;
        }

        // Release reused names first so the unique index accepts swaps and longer cycles (X-72).
        var reserved = new HashSet<string>(destinations.Keys, StringComparer.OrdinalIgnoreCase);
        reserved.UnionWith(existing.Select(f => f.Name));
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
        Guid typeId,
        IReadOnlyList<FieldInput> inputs,
        List<DocumentTypeField> existing,
        Dictionary<Guid, int> used,
        Dictionary<Guid, string> originalNames
    )
    {
        List<string> added = [];
        List<(string From, string To)> edited = [];
        for (var pos = 0; pos < inputs.Count; pos++)
        {
            var input = inputs[pos];
            var fieldType = input.FieldType!.Value;
            if (input.DocumentTypeFieldId is not { } fieldId)
            {
                db.Add(
                    new DocumentTypeField(typeId, input.Name, fieldType, input.IsMandatory, pos)
                );
                added.Add(input.Name);
                continue;
            }

            var field = existing.Find(f => f.Id == fieldId)
                ?? throw new InvalidRequestException(
                    $"fields[{pos}].documentTypeFieldId",
                    "This field is not part of the document type."
                );
            if (field.FieldType != fieldType && used.GetValueOrDefault(field.Id) > 0)
            {
                throw DomainException.InUse(
                    EntityReferences.Of((nameof(EmployeeDocumentFieldValue), used[field.Id]))
                );
            }

            if (
                !string.Equals(field.Name, input.Name, StringComparison.Ordinal)
                || field.FieldType != fieldType
                || field.IsMandatory != input.IsMandatory
                || field.Position != pos
            )
            {
                edited.Add((originalNames[field.Id], input.Name));
                field.Change(input.Name, fieldType, input.IsMandatory, pos);
            }
        }

        return (added, edited);
    }

    private static void RecordFieldChanges(
        List<FieldChange> changes,
        bool isNew,
        List<string> added,
        List<DocumentTypeField> removed,
        List<(string From, string To)> edited,
        Dictionary<Guid, string> originalNames
    )
    {
        if (added.Count > 0 && !isNew)
        {
            changes.Add(new("fieldsAdded", null, string.Join(", ", added)));
        }

        if (removed.Count > 0)
        {
            changes.Add(
                new(
                    "fieldsRemoved",
                    string.Join(", ", removed.Select(f => originalNames[f.Id])),
                    null
                )
            );
        }

        if (edited.Count > 0)
        {
            changes.Add(
                new(
                    "fieldsChanged",
                    string.Join(", ", edited.Select(e => e.From)),
                    string.Join(", ", edited.Select(e => e.To))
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
            : await db.Set<EmployeeDocumentFieldValue>()
                .Where(v => fieldIds.Contains(v.DocumentTypeFieldId))
                .GroupBy(v => v.DocumentTypeFieldId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.Key, g => g.Count, ct);

    private static void Compare(List<FieldChange> changes, string field, string from, string to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new(field, from, to));
        }
    }
}

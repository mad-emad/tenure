using System.Globalization;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.People;

/// <summary>How People writes values into audit events and file names (X-52).</summary>
public static class PeopleFormat
{
    public static string? Date(DateOnly? date) =>
        date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string? Text(object? value) =>
        value switch
        {
            null => null,
            DateOnly date => Date(date),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
}

/// <summary>
/// The fields an edit actually changed, for its one audit event (PPL-04, X-45). A sensitive field
/// keeps its name and loses its values (ACT-05).
/// </summary>
public sealed class ChangeSet
{
    private readonly List<FieldChange> _changes = [];

    public IReadOnlyList<FieldChange> Changes => _changes;

    public bool Any => _changes.Count > 0;

    public void Add(string field, object? from, object? to, bool sensitive = false)
    {
        var before = PeopleFormat.Text(from) ?? "";
        var after = PeopleFormat.Text(to) ?? "";
        if (string.Equals(before, after, StringComparison.Ordinal))
        {
            return;
        }

        _changes.Add(
            sensitive
                ? new FieldChange(field, null, null, Sensitive: true)
                : new FieldChange(field, before, after)
        );
    }

    /// <summary>The changes with companies, departments and people by name (ACT-08).</summary>
    public Task<IReadOnlyList<FieldChange>> NamedAsync(AppDbContext db, CancellationToken ct) =>
        ReferenceNames.NamedAsync(db, _changes, ct);
}

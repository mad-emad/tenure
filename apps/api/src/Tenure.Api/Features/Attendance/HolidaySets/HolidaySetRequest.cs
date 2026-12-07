using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.HolidaySets;

/// <summary>
/// A holiday set as creating and editing take it: its fields, its whole holiday list and the
/// shifts it is linked to (02-rules/shifts-and-holidays.md SHF-30 to SHF-32).
/// </summary>
public sealed record HolidaySetRequest
{
    public const int MaxHolidays = 200;
    public const int MaxShifts = 100;

    public sealed record HolidayInput
    {
        [Required]
        public required DateOnly? Date { get; init; }

        [Required, StringLength(Holiday.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    [Required, StringLength(HolidaySet.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(HolidaySet.DescriptionMaxLength)]
    public string? Description
    {
        get;
        init => field = TextInput.Clean(value);
    }

    /// <summary>From 1.00 to 10.00, two decimals; defaults to 1.00.</summary>
    [Range(typeof(decimal), "1", "10")]
    public decimal? PayMultiplier { get; init; }

    [MaxLength(MaxHolidays)]
    public IReadOnlyList<HolidayInput>? Holidays { get; init; }

    [MaxLength(MaxShifts)]
    public IReadOnlyList<Guid>? ShiftIds { get; init; }

    /// <summary>Two decimals at most and each date once (SHF-30), as field errors (400).</summary>
    public void Validate()
    {
        if (PayMultiplier is { } m && decimal.Round(m, 2) != m)
        {
            throw new InvalidRequestException("payMultiplier", "Use at most two decimals.");
        }

        var dates = (Holidays ?? []).Select(h => h.Date).ToList();
        if (dates.Distinct().Count() != dates.Count)
        {
            throw new InvalidRequestException("holidays", "A date appears at most once in a set.");
        }
    }

    /// <summary>
    /// Applies the fields, saves the whole holiday list (added, renamed, removed) and the shift
    /// links in the current unit of work; returns the audit changes (SHF-32).
    /// </summary>
    internal async Task<List<FieldChange>> ApplyAsync(
        AppDbContext db,
        HolidaySet set,
        bool isNew,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var shifts = await db.RequireReferencesAsync<Shift>(ShiftIds ?? [], "shiftIds", ct);
        List<FieldChange> changes = [];
        var multiplier = PayMultiplier ?? HolidaySet.MinPayMultiplier;
        if (!isNew)
        {
            Compare(changes, "name", set.Name, Name);
            Compare(changes, "description", set.Description, Description ?? "");
            Compare(changes, "payMultiplier", Money(set.PayMultiplier), Money(multiplier));
        }

        set.Change(Name, Description, multiplier);

        await ApplyHolidaysAsync(db, set, isNew, changes, ct);
        await ApplyLinksAsync(db, set, isNew, shifts, now, changes, ct);
        return changes;
    }

    private async Task ApplyHolidaysAsync(
        AppDbContext db,
        HolidaySet set,
        bool isNew,
        List<FieldChange> changes,
        CancellationToken ct
    )
    {
        var existing = isNew
            ? []
            : await db.Set<Holiday>().Where(h => h.HolidaySetId == set.Id).ToListAsync(ct);
        var wanted = (Holidays ?? []).ToDictionary(h => h.Date!.Value, h => h.Name);
        var removed = existing.Where(h => !wanted.ContainsKey(h.Date)).ToList();
        db.RemoveRange(removed);
        var renamed = new List<string>();
        foreach (var holiday in existing.Where(h => wanted.ContainsKey(h.Date)))
        {
            if (!string.Equals(holiday.Name, wanted[holiday.Date], StringComparison.Ordinal))
            {
                renamed.Add($"{Day(holiday.Date)} {holiday.Name} → {wanted[holiday.Date]}");
                holiday.Rename(wanted[holiday.Date]);
            }
        }

        var added = wanted
            .Where(w => existing.All(h => h.Date != w.Key))
            .Select(w => new Holiday(set.Id, w.Key, w.Value))
            .ToList();
        db.AddRange(added);
        if (added.Count > 0)
        {
            changes.Add(new FieldChange("holidaysAdded", null, List(added)));
        }

        if (removed.Count > 0)
        {
            changes.Add(new FieldChange("holidaysRemoved", List(removed), null));
        }

        if (renamed.Count > 0)
        {
            changes.Add(new FieldChange("holidaysRenamed", null, string.Join("; ", renamed)));
        }
    }

    private static async Task ApplyLinksAsync(
        AppDbContext db,
        HolidaySet set,
        bool isNew,
        IReadOnlyList<Shift> shifts,
        DateTimeOffset now,
        List<FieldChange> changes,
        CancellationToken ct
    )
    {
        var links = isNew
            ? []
            : await db.Set<ShiftHolidaySet>().Where(l => l.HolidaySetId == set.Id).ToListAsync(ct);
        var wanted = shifts.Select(s => s.Id).ToHashSet();
        var unlinked = links.Where(l => !wanted.Contains(l.ShiftId)).ToList();
        var linked = wanted.Except(links.Select(l => l.ShiftId)).ToList();
        db.RemoveRange(unlinked);
        db.AddRange(linked.Select(shiftId => new ShiftHolidaySet(shiftId, set.Id, now)));
        if (!isNew && (unlinked.Count > 0 || linked.Count > 0))
        {
            Compare(
                changes,
                "shiftIds",
                string.Join(", ", links.Select(l => l.ShiftId).Order()),
                string.Join(", ", wanted.Order())
            );
        }
    }

    private static void Compare(List<FieldChange> changes, string field, string from, string to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }

    private static string Money(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Day(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string List(IEnumerable<Holiday> holidays) =>
        string.Join("; ", holidays.OrderBy(h => h.Date).Select(h => $"{Day(h.Date)} {h.Name}"));
}

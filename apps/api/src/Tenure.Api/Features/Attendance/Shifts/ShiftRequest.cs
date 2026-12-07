using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Attendance.Shifts;

/// <summary>The fields of a shift as creating and editing take them (02-rules/shifts-and-holidays.md SHF-01 to SHF-05).</summary>
public sealed record ShiftRequest
{
    public const int MinFullDayMinutes = 30;

    [Required, StringLength(Shift.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Shift.DescriptionMaxLength)]
    public string? Description
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [Required]
    public required TagColor? Color { get; init; }

    /// <summary>Local time of day in the organization's zone.</summary>
    [Required]
    public required TimeOnly? StartTime { get; init; }

    /// <summary>Earlier than the start for an overnight shift; never equal to it.</summary>
    [Required]
    public required TimeOnly? EndTime { get; init; }

    [Required, Range(MinFullDayMinutes, Shift.MinutesPerDay)]
    public required int? FullDayMinutes { get; init; }

    /// <summary>More than zero and not more than the full-day minutes.</summary>
    [Required, Range(1, Shift.MinutesPerDay)]
    public required int? HalfDayMinutes { get; init; }

    /// <summary>0 to 180, and less than the full-day minutes (SHF-04).</summary>
    [Range(0, Shift.MaxShortfallAllowanceMinutes)]
    public int ShortfallAllowanceMinutes { get; init; }

    [Required, MinLength(1), MaxLength(7)]
    public required IReadOnlyList<DayOfWeek> WorkingDays { get; init; }

    [MaxLength(100)]
    public IReadOnlyList<Guid>? HolidaySetIds { get; init; }

    /// <summary>The cross-field checks of SHF-02 to SHF-04, as field errors (400).</summary>
    public void Validate()
    {
        if (StartTime == EndTime)
        {
            throw new InvalidRequestException(
                "endTime",
                "The end time must differ from the start time."
            );
        }

        if (HalfDayMinutes > FullDayMinutes)
        {
            throw new InvalidRequestException(
                "halfDayMinutes",
                "The half-day minimum must not be more than the full-day hours."
            );
        }

        if (ShortfallAllowanceMinutes >= FullDayMinutes)
        {
            throw new InvalidRequestException(
                "shortfallAllowanceMinutes",
                "The shortfall allowance must be less than the full-day hours."
            );
        }
    }

    /// <summary>Applies the fields and the holiday-set links (SHF-31), resolving every id (ISO-12).</summary>
    internal async Task ApplyAsync(
        AppDbContext db,
        Shift shift,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var sets = await db.RequireReferencesAsync<HolidaySet>(
            HolidaySetIds ?? [],
            "holidaySetIds",
            ct
        );
        shift.Change(
            Name,
            Description,
            Color!.Value,
            StartTime!.Value,
            EndTime!.Value,
            FullDayMinutes!.Value,
            HalfDayMinutes!.Value,
            ShortfallAllowanceMinutes,
            WorkingDays.Select(d => (int)d)
        );

        var wanted = sets.Select(s => s.Id).ToHashSet();
        var links = await db.Set<ShiftHolidaySet>()
            .Where(l => l.ShiftId == shift.Id)
            .ToListAsync(ct);
        db.RemoveRange(links.Where(l => !wanted.Contains(l.HolidaySetId)));
        db.AddRange(
            wanted
                .Except(links.Select(l => l.HolidaySetId))
                .Select(setId => new ShiftHolidaySet(shift.Id, setId, now))
        );
    }
}

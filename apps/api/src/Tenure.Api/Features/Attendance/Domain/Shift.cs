using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>A working pattern: hours, thresholds and working days (03-data-model.md DM-60).</summary>
public sealed class Shift : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const int MaxShortfallAllowanceMinutes = 180;
    public const int MinutesPerDay = 1440;

    /// <summary>Monday to Friday, numbered as <see cref="DayOfWeek"/>.</summary>
    public static readonly IReadOnlyList<int> DefaultWorkingDays = [1, 2, 3, 4, 5];

    private Shift() { } // for EF Core

    public Shift(
        string name,
        TimeOnly startTime,
        TimeOnly endTime,
        int fullDayMinutes,
        int halfDayMinutes,
        IEnumerable<int> workingDays
    )
    {
        Id = Guid.CreateVersion7();
        Name = name;
        StartTime = startTime;
        EndTime = endTime;
        FullDayMinutes = fullDayMinutes;
        HalfDayMinutes = halfDayMinutes;
        WorkingDays = [.. workingDays.Distinct().Order()];
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public TagColor Color { get; private set; } = TagColor.Blue;
    public TimeOnly StartTime { get; private set; }

    /// <summary>An end earlier than the start means the shift crosses midnight.</summary>
    public TimeOnly EndTime { get; private set; }

    public int FullDayMinutes { get; private set; }
    public int HalfDayMinutes { get; private set; }
    public int ShortfallAllowanceMinutes { get; private set; }

    /// <summary>Working days numbered as <see cref="DayOfWeek"/> (0 = Sunday).</summary>
    public int[] WorkingDays { get; private set; } = [.. DefaultWorkingDays];

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Sets the editable fields; the handler validates them (SHF-01 to SHF-05).</summary>
    public void Change(
        string name,
        string? description,
        TagColor color,
        TimeOnly startTime,
        TimeOnly endTime,
        int fullDayMinutes,
        int halfDayMinutes,
        int shortfallAllowanceMinutes,
        IEnumerable<int> workingDays
    )
    {
        Name = name;
        Description = description ?? "";
        Color = color;
        StartTime = startTime;
        EndTime = endTime;
        FullDayMinutes = fullDayMinutes;
        HalfDayMinutes = halfDayMinutes;
        ShortfallAllowanceMinutes = shortfallAllowanceMinutes;
        WorkingDays = [.. workingDays.Distinct().Order()];
    }

    /// <summary>Whether a shift instance starting on <paramref name="date"/> is a working one (SHF-05).</summary>
    public bool WorksOn(DateOnly date) => WorkingDays.Contains((int)date.DayOfWeek);
}

using System.ComponentModel.DataAnnotations;

namespace Tenure.Api.Common.Configuration;

/// <summary>
/// <c>Tenure:Demo</c> (08-self-hosting.md §3.2). When the demo is off, the other values are
/// ignored and not validated (CFG-07).
/// </summary>
public sealed class DemoOptions : IValidatableObject
{
    public const string Section = "Tenure:Demo";

    public bool Enabled { get; set; }

    public int LifetimeHours { get; set; } = 4;

    public int MaxLiveOrganizations { get; set; } = 200;

    public int StartsPerAddressPerHour { get; set; } = 3;

    public int ConcurrentProvisionings { get; set; } = 2;

    public int WritesPerMinute { get; set; } = 120;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enabled)
        {
            yield break;
        }

        (string Key, int Value, int Min, int Max)[] ranges =
        [
            ("LifetimeHours", LifetimeHours, 1, 24),
            ("MaxLiveOrganizations", MaxLiveOrganizations, 1, 2000),
            ("StartsPerAddressPerHour", StartsPerAddressPerHour, 1, 100),
            ("ConcurrentProvisionings", ConcurrentProvisionings, 1, 8),
            ("WritesPerMinute", WritesPerMinute, 0, 10000),
        ];
        foreach (var (key, value, min, max) in ranges)
        {
            if (value < min || value > max)
            {
                yield return new ValidationResult(
                    $"Tenure:Demo:{key} must be between {min} and {max}",
                    [key]
                );
            }
        }
    }
}

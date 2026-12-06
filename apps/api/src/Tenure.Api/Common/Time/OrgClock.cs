using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Common.Time;

/// <summary>
/// The organization's local date and time (05-architecture.md API-37, §3.9). The time zone comes
/// from the session's load when a person is signed in, otherwise from the entered organization's
/// row, read once per scope.
/// </summary>
public sealed class OrgClock(
    TimeProvider clock,
    CurrentUser user,
    TenantContext tenant,
    AppDbContext db
)
{
    private TimeZoneInfo? zone;

    /// <summary>The current instant in UTC.</summary>
    public DateTimeOffset Now => clock.GetUtcNow();

    /// <summary>The organization's today.</summary>
    public DateOnly Today => ToLocalDate(Now);

    /// <summary>The organization's wall-clock date and time now.</summary>
    public DateTime LocalNow => ToLocal(Now);

    public TimeZoneInfo Zone => zone ??= Resolve(LoadTimeZone());

    public DateOnly ToLocalDate(DateTimeOffset instant) => DateOnly.FromDateTime(ToLocal(instant));

    public DateTime ToLocal(DateTimeOffset instant) =>
        TimeZoneInfo.ConvertTime(instant, Zone).DateTime;

    /// <summary>The UTC instant of a local date and time in the organization's zone.</summary>
    public DateTimeOffset ToInstant(DateOnly date, TimeOnly time) => ToInstant(date, time, Zone);

    /// <summary>The local date in a zone, for code that works across organizations (the daily-task host).</summary>
    public static DateOnly LocalDate(DateTimeOffset instant, string timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Resolve(timeZone)).DateTime);

    public static DateTimeOffset ToInstant(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        // A local time skipped by a clock change does not exist; take the instant an hour later.
        if (zone.IsInvalidTime(local))
        {
            local = local.AddHours(1);
        }

        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }

    /// <summary>An IANA zone id (03-data-model.md DM-30); valid ids are checked where they are stored.</summary>
    public static TimeZoneInfo Resolve(string timeZone) =>
        TimeZoneInfo.FindSystemTimeZoneById(timeZone);

    /// <summary>Whether a string is a time zone id this system knows.</summary>
    public static bool IsKnownZone(string timeZone) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var found) && found.HasIanaId;

    private string LoadTimeZone()
    {
        if (user.IsSignedIn)
        {
            return user.TimeZone;
        }

        var organizationId = tenant.OrganizationId
            ?? throw new InvalidOperationException(
                "The organization's clock needs an entered organization."
            );
        return db.Set<Organization>()
            .Where(o => o.Id == organizationId)
            .Select(o => o.TimeZone)
            .Single();
    }
}

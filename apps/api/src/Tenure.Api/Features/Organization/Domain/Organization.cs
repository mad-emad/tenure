using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization.Domain;

/// <summary>
/// The employer (03-data-model.md DM-30). Global, not organization-owned: every other row belongs
/// to one. Created only by <c>IOrganizationFactory</c> (05-architecture.md §3.4).
/// </summary>
public sealed class Organization : IAudited
{
    public const int NameMaxLength = 100;
    public const int TimeZoneMaxLength = 64;
    public const int EmployeeNumberPrefixMaxLength = 10;
    public const int HeroTextMaxLength = 2000;
    public const int MissionTextMaxLength = 4000;
    public const int ValuesTextMaxLength = 4000;
    public const int DemoStartKeyMaxLength = 64;
    public const string DefaultEmployeeNumberPrefix = "EMP-";

    private Organization() { } // for EF Core

    private Organization(Guid id, string name, string timeZone, string currency)
    {
        Id = id;
        Name = name;
        TimeZone = timeZone;
        Currency = currency;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public string TimeZone { get; private set; } = "";
    public string Currency { get; private set; } = "";
    public string EmployeeNumberPrefix { get; private set; } = DefaultEmployeeNumberPrefix;
    public int NextEmployeeNumber { get; private set; } = 1;
    public string HeroText { get; private set; } = "";
    public string MissionText { get; private set; } = "";
    public string ValuesText { get; private set; } = "";
    public bool IsDemo { get; private set; }
    public DateTimeOffset? DemoExpiresAt { get; private set; }
    public Guid? DemoAdminId { get; private set; }
    public Guid? DemoTeamLeadId { get; private set; }
    public Guid? DemoContributorId { get; private set; }
    public int DemoChangesUsed { get; private set; }
    public string? DemoStartKey { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>A real organization: created by first-run setup or by the test builder.</summary>
    public static Organization Real(Guid id, string name, string timeZone, string currency) =>
        new(id, name, timeZone, currency);

    /// <summary>A demo organization with its three demo people chosen in advance (DEMO-20).</summary>
    public static Organization Demo(
        Guid id,
        string name,
        string timeZone,
        string currency,
        DateTimeOffset expiresAt,
        Guid adminId,
        Guid teamLeadId,
        Guid contributorId,
        string? startKey
    ) =>
        new(id, name, timeZone, currency)
        {
            IsDemo = true,
            DemoExpiresAt = expiresAt,
            DemoAdminId = adminId,
            DemoTeamLeadId = teamLeadId,
            DemoContributorId = contributorId,
            DemoStartKey = startKey,
        };

    /// <summary>
    /// Sets the settings an Admin edits (ORG-02 to ORG-05); the handler has cleaned and checked
    /// them. The next employee number is never edited here (ORG-05).
    /// </summary>
    public void ChangeSettings(string name, string timeZone, string currency, string prefix)
    {
        Name = name;
        TimeZone = timeZone;
        Currency = currency;
        EmployeeNumberPrefix = prefix;
    }

    /// <summary>Sets the three texts of the About page (ORG-41).</summary>
    public void ChangeAbout(string heroText, string missionText, string valuesText)
    {
        HeroText = heroText;
        MissionText = missionText;
        ValuesText = valuesText;
    }

    /// <summary>
    /// The demo story's numbering (09-demo.md §5.2): its roster carries fixed numbers, so the
    /// counter continues after them. Only the demo seed calls this.
    /// </summary>
    public void UseDemoNumbering(string prefix, int nextEmployeeNumber)
    {
        EmployeeNumberPrefix = prefix;
        NextEmployeeNumber = nextEmployeeNumber;
    }

    /// <summary>
    /// Raises the employee number counter to <paramref name="next"/>; it never goes down, so a
    /// number is never given twice (PPL-12, PPL-13).
    /// </summary>
    public void RaiseNextEmployeeNumber(int next)
    {
        if (next > NextEmployeeNumber)
        {
            NextEmployeeNumber = next;
        }
    }

    /// <summary>True for a demo organization whose expiry has passed (DEMO-26).</summary>
    public bool IsExpiredDemo(DateTimeOffset now) => IsDemo && DemoExpiresAt <= now;

    /// <summary>
    /// Takes the next employee number in memory, for an organization created in this unit of work
    /// before its row exists; afterwards numbers come from <c>RowLocks</c> (DM-153, PPL-11).
    /// </summary>
    public string TakeFirstEmployeeNumber()
    {
        var number = FormatEmployeeNumber(EmployeeNumberPrefix, NextEmployeeNumber);
        NextEmployeeNumber++;
        return number;
    }

    /// <summary>The prefix followed by the counter padded with zeros to at least four digits (PPL-11).</summary>
    public static string FormatEmployeeNumber(string prefix, int counter) =>
        prefix + counter.ToString("D4", System.Globalization.CultureInfo.InvariantCulture);
}

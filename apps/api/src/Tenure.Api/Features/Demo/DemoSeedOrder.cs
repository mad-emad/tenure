namespace Tenure.Api.Features.Demo;

/// <summary>
/// The order in which the organization factory runs the modules' demo seeds (05-architecture.md
/// API-41, 09-demo.md SEED-07): structure, then people, then their records, then what is written
/// about those records. Each <c>IDemoSeed.Order</c> returns one of these values, and no two seeds
/// share one.
/// </summary>
public static class DemoSeedOrder
{
    /// <summary>Numbering, companies, departments and the About page (§5.2).</summary>
    public const int Organization = 100;

    /// <summary>The roster, reporting lines and accounts (§5.2).</summary>
    public const int People = 200;

    /// <summary>Shifts, holidays and assignments (§5.3).</summary>
    public const int Attendance = 300;

    /// <summary>Policies, grants and requests (§5.4); before the attendance records they exclude.</summary>
    public const int Leave = 400;

    /// <summary>Check-ins, check-outs and corrections (§5.3, §5.5); after leave.</summary>
    public const int AttendanceRecords = 500;

    /// <summary>Pay structures and loans (§5.6, §5.7).</summary>
    public const int Compensation = 600;

    /// <summary>Expense claims (§5.8).</summary>
    public const int Expenses = 700;

    /// <summary>Assets and their assignments (§5.9).</summary>
    public const int Assets = 800;

    /// <summary>Hiring cases (§5.11).</summary>
    public const int Hiring = 900;

    /// <summary>Exits (§5.12); after hiring.</summary>
    public const int Exits = 950;

    /// <summary>Employee and organization documents (§5.10).</summary>
    public const int Documents = 1000;

    /// <summary>Announcements (§5.13).</summary>
    public const int Announcements = 1100;

    /// <summary>Praise (§5.13); after announcements.</summary>
    public const int Praise = 1150;

    /// <summary>Notifications about what came before (§5.14).</summary>
    public const int Notifications = 1200;

    /// <summary>The audit trail of every seeded decision; last (§5.14, SEED-62).</summary>
    public const int Activity = 1300;
}

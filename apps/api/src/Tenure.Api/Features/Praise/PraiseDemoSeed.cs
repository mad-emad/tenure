using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Praise.Domain;

namespace Tenure.Api.Features.Praise;

/// <summary>
/// The Praise module's part of the demo story (09-demo.md SEED-55): 30 praise messages over the
/// last 40 working days — four named plus 26 generated deterministically across active people.
/// </summary>
public sealed class PraiseDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>After announcements, before notifications (API-41).</summary>
    public int Order => Demo.DemoSeedOrder.Praise;

    private const int RosterSize = 56;

    // #28 is Invited (not Active), #52 is Ended, and some roster numbers have no person
    // (09-demo.md §5.2).
    private static bool IsActive(DemoSeedContext context, int rosterNumber) =>
        rosterNumber is not (28 or 52) && Exists(context, rosterNumber);

    private static bool Exists(DemoSeedContext context, int rosterNumber)
    {
        try
        {
            context.Get($"employee:{rosterNumber}");
            return true;
        }
        catch (KeyNotFoundException)
        {
            return false;
        }
    }

    private static readonly string[] FormulaMessages =
    [
        "Thanks for jumping into the code review so quickly.",
        "Great preparation ahead of the customer walkthrough.",
        "Appreciate the clear write-up — saved the whole team an hour.",
        "Always calm and thorough when debugging tricky issues.",
        "Thanks for helping onboard our newest teammate this week.",
        "Really thoughtful feedback during the planning session.",
        "Thanks for keeping the release checklist spotless.",
        "Going the extra mile for a customer who needed a quick answer.",
    ];

    private static readonly PraiseBadge[] AllBadges = Enum.GetValues<PraiseBadge>();

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var calendar = new DemoCalendar(context.Today);
        var now = clock.Now;
        var entries = new List<(Domain.Praise Record, DateTimeOffset PostedAt)>();

        AddNamed(context, calendar, now, entries);
        AddFormula(context, calendar, now, entries);

        await db.SaveChangesAsync(ct);

        foreach (var (record, postedAt) in entries)
        {
            db.Entry(record).Property(p => p.CreatedAt).CurrentValue = postedAt;
        }

        await db.SaveChangesAsync(ct);
    }

    private void AddNamed(
        DemoSeedContext context,
        DemoCalendar calendar,
        DateTimeOffset now,
        List<(Domain.Praise Record, DateTimeOffset PostedAt)> entries
    )
    {
        Add(
            context,
            entries,
            14,
            15,
            PraiseBadge.TeamPlayer,
            "Zero-downtime database migration. Calm, careful, done.",
            At(calendar, now, 4, 14),
            "praise:amara-from-14"
        );
        Add(
            context,
            entries,
            2,
            14,
            PraiseBadge.LeadershipImpact,
            "Thanks for running the incident review so clearly.",
            At(calendar, now, 2, 15),
            "praise:mateo-from-2"
        );
        Add(
            context,
            entries,
            15,
            18,
            PraiseBadge.HighFive,
            "Thanks for pairing on the deploy scripts.",
            At(calendar, now, 7, 13),
            "praise:kwame-from-15"
        );
        Add(
            context,
            entries,
            1,
            2,
            PraiseBadge.LeavingALegacy,
            "The new onboarding checklist is a big step up.",
            At(calendar, now, 12, 10),
            "praise:lina-from-1"
        );
    }

    private void AddFormula(
        DemoSeedContext context,
        DemoCalendar calendar,
        DateTimeOffset now,
        List<(Domain.Praise Record, DateTimeOffset PostedAt)> entries
    )
    {
        for (var k = 1; k <= 26; k++)
        {
            var giver = NextActive(context, ((5 * k) % RosterSize) + 1);
            var recipient = NextActive(context, ((11 * k + 3) % RosterSize) + 1, exclude: giver);
            var workingDaysAgo = 1 + ((2 * k) % 40);
            Add(
                context,
                entries,
                giver,
                recipient,
                AllBadges[k % AllBadges.Length],
                FormulaMessages[k % FormulaMessages.Length],
                At(calendar, now, workingDaysAgo)
            );
        }
    }

    private void Add(
        DemoSeedContext context,
        List<(Domain.Praise Record, DateTimeOffset PostedAt)> entries,
        int giver,
        int recipient,
        PraiseBadge badge,
        string message,
        DateTimeOffset postedAt,
        string? registerKey = null
    )
    {
        var praise = new Domain.Praise(
            context.Get($"employee:{giver}"),
            context.Get($"employee:{recipient}"),
            badge,
            message
        );
        db.Add(praise);
        entries.Add((praise, postedAt));
        if (registerKey is not null)
        {
            context.Register(registerKey, praise.Id);
        }
    }

    private DateTimeOffset At(
        DemoCalendar calendar,
        DateTimeOffset now,
        int workingDaysAgo,
        int hour = 11
    )
    {
        var instant = clock.ToInstant(calendar.Before(workingDaysAgo), new TimeOnly(hour, 0));
        return instant <= now ? instant : now.AddMinutes(-1);
    }

    private static int NextActive(DemoSeedContext context, int start, int? exclude = null)
    {
        var current = start;
        while (!IsActive(context, current) || current == exclude)
        {
            current = (current % RosterSize) + 1;
        }

        return current;
    }
}

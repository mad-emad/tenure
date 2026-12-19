using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Assets;

/// <summary>
/// Assets' part of the demo story (09-demo.md §5.9, SEED-45 to SEED-47): 3 categories, 8 types
/// and 55 assets (48 Assigned, 3 Available, 2 UnderMaintenance, 1 Disposed, 1 Lost) with full
/// history entries dated relative to T. Every asset carries one photo, the built-in sample of its
/// type, so no asset of the demo is without a picture.
/// </summary>
public sealed class AssetsDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>After Expenses (700) and People (200) (API-41).</summary>
    public int Order => Demo.DemoSeedOrder.Assets;

    private static readonly TimeOnly EventTime = new(10, 0);

    private sealed class SeedState(
        DemoSeedContext context,
        DemoCalendar calendar,
        DateTimeOffset now,
        Guid? adminId,
        Dictionary<int, Employee> employees,
        Dictionary<string, AssetType> types
    )
    {
        public DemoSeedContext Context { get; } = context;
        public DemoCalendar Calendar { get; } = calendar;
        public DateOnly Today => Calendar.Today;
        public DateTimeOffset Now { get; } = now;
        public Guid? AdminId { get; } = adminId;
        public Dictionary<int, Employee> Employees { get; } = employees;
        public Dictionary<string, AssetType> Types { get; } = types;
        public Dictionary<string, int> Counters { get; } = new(StringComparer.Ordinal);
        public List<(Asset Asset, DateTimeOffset CreatedAt)> Seeded { get; } = [];

        public string NextTag(string code)
        {
            var next = Counters.GetValueOrDefault(code) + 1;
            Counters[code] = next;
            return $"NSL-{code}-{next.ToString("000", CultureInfo.InvariantCulture)}";
        }
    }

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var employees = await LoadRosterAsync(context, ct);
        if (employees.Count == 0)
        {
            return;
        }

        var adminId = employees.TryGetValue(2, out var lina) ? lina.Id : (Guid?)null;
        var state = new SeedState(
            context,
            new DemoCalendar(context.Today),
            clock.Now,
            adminId,
            employees,
            AddCategoriesAndTypes(context)
        );

        SeedActiveLaptops(state);
        SeedAssignedExtras(state);
        SeedUnassigned(state);

        await db.SaveChangesAsync(ct);

        foreach (var (asset, createdAt) in state.Seeded)
        {
            db.Entry(asset).Property(a => a.CreatedAt).CurrentValue =
                createdAt <= state.Now ? createdAt : state.Now;
        }

        await db.SaveChangesAsync(ct);
    }

    private DateTimeOffset InstantOn(SeedState state, DateOnly date)
    {
        var at = clock.ToInstant(date, EventTime);
        return at <= state.Now ? at : state.Now;
    }

    private Asset AddAsset(
        SeedState state,
        string typeKey,
        string code,
        string name,
        string description,
        DateOnly purchasedOn,
        AssetCondition condition,
        DateTimeOffset createdAt
    )
    {
        var type = state.Types[typeKey];
        var tag = state.NextTag(code);
        var asset = new Asset(type.Id, tag, name, purchasedOn);
        asset.ChangeDetails(
            type,
            tag,
            name,
            description,
            purchasedOn,
            purchasedOn.AddYears(3),
            condition
        );
        db.Add(asset);
        db.Add(
            new AssetHistoryEntry(
                asset.Id,
                AssetHistoryKind.Created,
                createdAt,
                state.AdminId,
                holderId: null,
                oldValue: null,
                newValue: null,
                note: ""
            )
        );
        db.Add(Photo(typeKey, asset.Id));
        state.Seeded.Add((asset, createdAt));
        return asset;
    }

    /// <summary>The sample photo of an asset type: <c>asset-phone.jpg</c>; both monitors share one.</summary>
    private static string PhotoFile(string typeKey) =>
        typeKey.StartsWith("monitor", StringComparison.Ordinal)
            ? "asset-monitor.jpg"
            : $"asset-{typeKey}.jpg";

    private static StoredFile Photo(string typeKey, Guid assetId)
    {
        var name = PhotoFile(typeKey);
        var sample = SampleFiles.Find(DiskFileStore.SamplePrefix + name)
            ?? throw new InvalidOperationException($"Missing sample {name}.");
        return StoredFile.Sample(FileOwnerKind.AssetImage, assetId, sample);
    }

    // SEED-46: One laptop for every Active person (39 people: everyone but #28 Invited and #52 Ended).
    private void SeedActiveLaptops(SeedState state)
    {
        var wd6 = state.Calendar.Before(6);
        var wd10 = state.Calendar.Before(10);

        foreach (var (number, employee) in state.Employees.OrderBy(kv => kv.Key))
        {
            if (number is 28 or 52)
            {
                continue;
            }

            var large = number is >= 13 and <= 38;
            var assignedOn = number == 22 ? wd6 : employee.JoiningDate;
            var purchasedOn = number == 22 ? wd10 : assignedOn.AddDays(-7);
            if (purchasedOn > state.Today)
            {
                purchasedOn = state.Today;
            }

            var createdAt = InstantOn(state, purchasedOn);
            var assignedAt = InstantOn(state, assignedOn);
            if (assignedAt < createdAt)
            {
                createdAt = assignedAt;
            }

            var condition =
                number == 22 || (state.Today.DayNumber - purchasedOn.DayNumber) < 90
                    ? AssetCondition.New
                    : AssetCondition.Good;
            var laptop = AddAsset(
                state,
                large ? "laptop-16-inch" : "laptop-14-inch",
                large ? "LAP16" : "LAP14",
                large ? "Northstar Pro 16" : "Northstar Air 14",
                number == 22 ? "Replacement laptop while previous unit is in maintenance." : "",
                purchasedOn,
                condition,
                createdAt
            );
            laptop.Assign(employee);
            db.Add(
                new AssetHistoryEntry(
                    laptop.Id,
                    AssetHistoryKind.Assigned,
                    assignedAt,
                    state.AdminId,
                    employee.Id,
                    oldValue: null,
                    newValue: null,
                    note: number == 22 ? "Replacement issued" : ""
                )
            );
            RegisterKeyLaptop(state.Context, number, laptop.Id);
        }
    }

    private static void RegisterKeyLaptop(DemoSeedContext context, int number, Guid id)
    {
        if (number == 15)
        {
            context.Register("asset:amara-laptop", id);
        }
        else if (number == 22)
        {
            context.Register("asset:rafael-laptop", id);
        }
        else if (number == 47)
        {
            context.Register("asset:ethan-laptop", id);
        }
    }

    private void SeedAssignedExtras(SeedState state)
    {
        (int Number, string Type, string Code, string Name, string Desc, string? Key)[] extras =
        [
            (15, "monitor-27-inch", "MON27", "Studio Display 27\"", "", null),
            (2, "monitor-27-inch", "MON27", "Studio Display 27\"", "", null),
            (32, "monitor-27-inch", "MON27", "Studio Display 27\"", "", null),
            (14, "monitor-32-inch", "MON32", "UltraSharp 32\" 4K", "", null),
            (14, "phone", "PHN", "On-call phone", "Platform on-call handset", "asset:mateo-phone"),
            (49, "phone", "PHN", "Support escalation phone", "Customer support duty phone", null),
            (51, "headset", "HDS", "Noise-cancelling headset", "Support desk headset", null),
            (53, "headset", "HDS", "Noise-cancelling headset", "Support desk headset", null),
            (16, "docking-station", "DCK", "Thunderbolt 4 dock", "", null),
        ];

        foreach (var extra in extras)
        {
            if (!state.Employees.TryGetValue(extra.Number, out var person))
            {
                continue;
            }

            var purchasedOn = person.JoiningDate.AddDays(-7);
            if (purchasedOn > state.Today)
            {
                purchasedOn = state.Today;
            }

            var asset = AddAsset(
                state,
                extra.Type,
                extra.Code,
                extra.Name,
                extra.Desc,
                purchasedOn,
                AssetCondition.Good,
                InstantOn(state, purchasedOn)
            );
            asset.Assign(person);
            db.Add(
                new AssetHistoryEntry(
                    asset.Id,
                    AssetHistoryKind.Assigned,
                    InstantOn(state, person.JoiningDate),
                    state.AdminId,
                    person.Id,
                    oldValue: null,
                    newValue: null,
                    note: ""
                )
            );
            if (extra.Key is not null)
            {
                state.Context.Register(extra.Key, asset.Id);
            }
        }
    }

    // SEED-47: 3 Available, 2 UnderMaintenance (one formerly Rafael's), 1 Disposed, 1 Lost.
    private void SeedUnassigned(SeedState state)
    {
        SeedAvailablePool(state);
        SeedRafaelMaintenanceLaptop(state);
        SeedRetiredAndDamaged(state);
    }

    private void SeedAvailablePool(SeedState state)
    {
        AddAsset(
            state,
            "laptop-14-inch",
            "LAP14",
            "Northstar Air 14",
            "Spare pool laptop",
            state.Today.AddDays(-30),
            AssetCondition.New,
            InstantOn(state, state.Today.AddDays(-30))
        );
        AddAsset(
            state,
            "monitor-27-inch",
            "MON27",
            "Studio Display 27\"",
            "Spare display",
            state.Today.AddDays(-45),
            AssetCondition.New,
            InstantOn(state, state.Today.AddDays(-45))
        );
        AddAsset(
            state,
            "tablet",
            "TAB",
            "Field Tablet 11\"",
            "Shared testing tablet",
            state.Today.AddDays(-60),
            AssetCondition.New,
            InstantOn(state, state.Today.AddDays(-60))
        );
    }

    private Asset AddDemoAsset(
        SeedState state,
        string typeKey,
        string code,
        string name,
        string description,
        int daysAgo,
        AssetCondition condition
    )
    {
        var purchasedOn = state.Today.AddDays(-daysAgo);
        return AddAsset(
            state,
            typeKey,
            code,
            name,
            description,
            purchasedOn,
            condition,
            InstantOn(state, purchasedOn)
        );
    }

    private void SeedRetiredAndDamaged(SeedState state)
    {
        var maintMonitor = AddDemoAsset(
            state,
            "monitor-32-inch",
            "MON32",
            "UltraSharp 32\" 4K",
            "Panel repair",
            200,
            AssetCondition.Fair
        );
        var (monPrev, _) = maintMonitor.SendToMaintenance();
        AddStatusHistory(
            state,
            maintMonitor.Id,
            state.Calendar.Before(10),
            monPrev,
            AssetStatus.UnderMaintenance,
            "Backlight flicker"
        );

        var disposed = AddDemoAsset(
            state,
            "laptop-14-inch",
            "LAP14",
            "Northstar Air 14 (2022)",
            "Retired workstation",
            1200,
            AssetCondition.Poor
        );
        var (dispPrev, _) = disposed.DisposeAsset();
        AddStatusHistory(
            state,
            disposed.Id,
            state.Today.AddDays(-90),
            dispPrev,
            AssetStatus.Disposed,
            "End of life"
        );
        state.Context.Register("asset:disposed-laptop", disposed.Id);

        var lost = AddDemoAsset(
            state,
            "laptop-14-inch",
            "LAP14",
            "Northstar Air 14 (2024)",
            "",
            500,
            AssetCondition.Good
        );
        var (lostPrev, _) = lost.MarkLost();
        AddStatusHistory(
            state,
            lost.Id,
            state.Today.AddDays(-150),
            lostPrev,
            AssetStatus.Lost,
            "Left in a taxi; reported to the insurer"
        );
        state.Context.Register("asset:lost-laptop", lost.Id);
    }

    private void AddStatusHistory(
        SeedState state,
        Guid assetId,
        DateOnly date,
        AssetStatus previous,
        AssetStatus next,
        string note
    ) =>
        db.Add(
            new AssetHistoryEntry(
                assetId,
                AssetHistoryKind.StatusChanged,
                InstantOn(state, date),
                state.AdminId,
                holderId: null,
                previous.ToString(),
                next.ToString(),
                note
            )
        );

    private void SeedRafaelMaintenanceLaptop(SeedState state)
    {
        if (!state.Employees.TryGetValue(22, out var rafael))
        {
            return;
        }

        var purchasedOn = rafael.JoiningDate.AddDays(-7);
        var maintAt = InstantOn(state, state.Calendar.Before(6));
        var laptop = AddAsset(
            state,
            "laptop-16-inch",
            "LAP16",
            "Northstar Pro 16",
            "In service for keyboard replacement.",
            purchasedOn,
            AssetCondition.Fair,
            InstantOn(state, purchasedOn)
        );
        laptop.Assign(rafael);
        db.Add(
            new AssetHistoryEntry(
                laptop.Id,
                AssetHistoryKind.Assigned,
                InstantOn(state, rafael.JoiningDate),
                state.AdminId,
                rafael.Id,
                oldValue: null,
                newValue: null,
                note: ""
            )
        );
        var (prevStatus, formerHolderId) = laptop.SendToMaintenance();
        db.Add(
            new AssetHistoryEntry(
                laptop.Id,
                AssetHistoryKind.Returned,
                maintAt,
                state.AdminId,
                formerHolderId,
                oldValue: null,
                newValue: null,
                note: "Keyboard replacement"
            )
        );
        db.Add(
            new AssetHistoryEntry(
                laptop.Id,
                AssetHistoryKind.StatusChanged,
                maintAt,
                state.AdminId,
                formerHolderId,
                prevStatus.ToString(),
                AssetStatus.UnderMaintenance.ToString(),
                note: "Keyboard replacement"
            )
        );
        state.Context.Register("asset:rafael-maintenance-laptop", laptop.Id);
    }

    private async Task<Dictionary<int, Employee>> LoadRosterAsync(
        DemoSeedContext context,
        CancellationToken ct
    )
    {
        var idToNumber = new Dictionary<Guid, int>();
        for (var r = 1; r <= 56; r++)
        {
            try
            {
                idToNumber[context.Get($"employee:{r}")] = r;
            }
            catch (KeyNotFoundException)
            {
                // Roster numbers with no person (09-demo.md §5.2), or a test's partial roster.
            }
        }

        if (idToNumber.Count == 0)
        {
            return [];
        }

        var employees = await db.Set<Employee>()
            .Where(e => idToNumber.Keys.Contains(e.Id))
            .ToListAsync(ct);
        return employees.ToDictionary(e => idToNumber[e.Id]);
    }

    private Dictionary<string, AssetType> AddCategoriesAndTypes(DemoSeedContext context)
    {
        var computers = new AssetCategory("Computers", "Laptops and portable workstations.");
        var displays = new AssetCategory("Displays", "External desktop monitors.");
        var accessories = new AssetCategory(
            "Accessories",
            "Phones, tablets, headsets and docking stations."
        );
        db.AddRange(computers, displays, accessories);
        context.Register("asset-category:computers", computers.Id);
        context.Register("asset-category:displays", displays.Id);
        context.Register("asset-category:accessories", accessories.Id);

        (string Key, AssetCategory Category, string Name, string Icon, TagColor Color)[] defs =
        [
            ("laptop-14-inch", computers, "Laptop 14-inch", "laptop", TagColor.Blue),
            ("laptop-16-inch", computers, "Laptop 16-inch", "laptop", TagColor.Violet),
            ("monitor-27-inch", displays, "Monitor 27-inch", "monitor", TagColor.Cyan),
            ("monitor-32-inch", displays, "Monitor 32-inch", "monitor", TagColor.Emerald),
            ("phone", accessories, "Phone", "smartphone", TagColor.Amber),
            ("tablet", accessories, "Tablet", "tablet", TagColor.Orange),
            ("headset", accessories, "Headset", "headphones", TagColor.Pink),
            ("docking-station", accessories, "Docking station", "hard-drive", TagColor.Red),
        ];

        var result = new Dictionary<string, AssetType>(StringComparer.Ordinal);
        foreach (var def in defs)
        {
            var type = new AssetType(def.Category.Id, def.Name, "");
            type.Change(def.Category, def.Name, "", def.Icon, def.Color);
            db.Add(type);
            context.Register($"asset-type:{def.Key}", type.Id);
            result[def.Key] = type;
        }

        return result;
    }
}

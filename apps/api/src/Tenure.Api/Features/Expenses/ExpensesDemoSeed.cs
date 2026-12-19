using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Expenses;

/// <summary>
/// Expenses' part of the demo story (09-demo.md §5.8, SEED-40): the three categories with their
/// fields, claims E1 to E12 and the 13 further paid claims. Decisions and payments are dated by
/// working days before T through <see cref="DemoCalendar"/>. A claim whose person is not in the
/// roster is left out. Receipts point at the built-in samples (X-64) when they are installed.
/// </summary>
public sealed class ExpensesDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>After Compensation (600) and every person (API-41).</summary>
    public int Order => Demo.DemoSeedOrder.Expenses;

    private static readonly TimeOnly SubmissionTime = new(9, 0);
    private static readonly TimeOnly DecisionTime = new(11, 0);
    private static readonly TimeOnly PaymentTime = new(15, 0);

    private const string Travel = "Travel";
    private const string Equipment = "Equipment";
    private const string Meals = "Meals and entertainment";

    private sealed record ItemSeed(string Title, decimal Amount, string? Receipt = null);

    private sealed record ClaimSeed(
        string Key,
        int Number,
        string Category,
        string Title,
        IReadOnlyList<ItemSeed> Items,
        IReadOnlyList<string> Values,
        int SubmittedBack,
        ExpenseRequestStatus Status = ExpenseRequestStatus.Waiting,
        int? Decider = null,
        int? DecidedBack = null,
        string? Rejection = null,
        int? Payer = null,
        int? PaidBack = null
    );

    // 09-demo.md §5.8: E1 to E12. Values follow the category's field order.
    private static readonly ClaimSeed[] Claims =
    [
        new(
            "e1",
            14,
            Travel,
            "Platform engineering conference",
            [
                new("Flight", 612.40m, "receipt-flight.pdf"),
                new("Hotel, 3 nights", 684.00m, "receipt-hotel.png"),
                new("Conference registration", 190.00m, "receipt-generic.pdf"),
            ],
            ["Lisbon", "Platform engineering conference"],
            SubmittedBack: 2
        ),
        new(
            "e2",
            16,
            Equipment,
            "Mechanical keyboard",
            [new("Mechanical keyboard", 149.00m)],
            ["KeyWorks"],
            1
        ),
        new(
            "e3",
            44,
            Meals,
            "Client dinner",
            [new("Client dinner", 236.50m, "receipt-meal.png")],
            ["4"],
            3
        ),
        new(
            "e4",
            7,
            Equipment,
            "Replacement laptop charger",
            [new("Replacement laptop charger", 79.00m)],
            ["PowerHub"],
            1
        ),
        new(
            "e5",
            15,
            Equipment,
            "USB-C dock",
            [new("USB-C dock", 129.99m, "receipt-generic.pdf")],
            ["DockPoint"],
            6,
            ExpenseRequestStatus.Approved,
            Decider: 14,
            DecidedBack: 4
        ),
        new(
            "e6",
            30,
            Travel,
            "Data meetup",
            [new("Train", 84.20m)],
            ["Rotterdam", "Data meetup"],
            5,
            ExpenseRequestStatus.Approved,
            Decider: 25,
            DecidedBack: 3
        ),
        new(
            "e7",
            15,
            Meals,
            "Team lunch after the release",
            [new("Team lunch after the release", 96.00m, "receipt-meal.png")],
            ["5"],
            25,
            ExpenseRequestStatus.Paid,
            Decider: 14,
            DecidedBack: 23,
            Payer: 2,
            PaidBack: 20
        ),
        new(
            "e8",
            14,
            Travel,
            "Train tickets",
            [new("Train tickets", 58.00m)],
            ["Partner office"],
            34,
            ExpenseRequestStatus.Paid,
            Decider: 13,
            DecidedBack: 32,
            Payer: 2,
            PaidBack: 30
        ),
        new(
            "e9",
            41,
            Travel,
            "Taxi",
            [new("Taxi", 45.00m)],
            ["Airport"],
            10,
            ExpenseRequestStatus.Rejected,
            Decider: 40,
            DecidedBack: 9,
            Rejection: "Duplicate of the claim filed the same day."
        ),
        new(
            "e10",
            45,
            Meals,
            "Client lunch",
            [new("Client lunch", 310.00m)],
            ["2"],
            13,
            ExpenseRequestStatus.Rejected,
            Decider: 39,
            DecidedBack: 12,
            Rejection: "Above the per-person limit. Please resubmit with the attendee list."
        ),
        new(
            "e11",
            4,
            Travel,
            "Parking",
            [new("Parking", 32.00m)],
            ["Career fair"],
            29,
            ExpenseRequestStatus.Rejected,
            Decider: 2,
            DecidedBack: 28,
            Rejection: "Covered by the event organiser."
        ),
        new(
            "e12",
            2,
            Travel,
            "Train and taxi",
            [new("Train and taxi", 214.60m, "receipt-generic.pdf")],
            ["University career day"],
            22,
            ExpenseRequestStatus.Paid,
            Decider: 1,
            DecidedBack: 21,
            Payer: 1,
            PaidBack: 18
        ),
    ];

    /// <summary>SEED-40: the roster numbers with one further paid claim each.</summary>
    public static readonly int[] FurtherPaid = [8, 9, 13, 25, 26, 27, 31, 32, 33, 36, 39, 40, 50];

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var calendar = new DemoCalendar(context.Today);
        var categories = AddCategories(context);
        var managers = await LoadManagersAsync(context, ct);
        var claims = Claims.Concat(FurtherPaid.Select(r => Further(r, managers)));
        List<(ExpenseRequest Request, DateOnly Submitted)> submissions = [];
        foreach (var claim in claims)
        {
            if (AddClaim(context, calendar, categories, claim) is { } request)
            {
                submissions.Add((request, calendar.Before(claim.SubmittedBack)));
            }
        }

        await db.SaveChangesAsync(ct);
        // The insert stamps CreatedAt with now. Apply the story's timestamps once the rows exist.
        foreach (var (request, submitted) in submissions)
        {
            db.Entry(request).Property(row => row.CreatedAt).CurrentValue = new[]
            {
                clock.ToInstant(submitted, SubmissionTime),
                clock.Now,
                request.DecidedAt ?? clock.Now,
                request.PaidAt ?? clock.Now,
            }.Min();
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task<Dictionary<int, int?>> LoadManagersAsync(
        DemoSeedContext context,
        CancellationToken ct
    )
    {
        var numberById = new Dictionary<Guid, int>();
        for (var r = 1; r <= 56; r++)
        {
            if (TryPerson(context, r, out var id))
            {
                numberById[id] = r;
            }
        }

        var rows = await db.Set<Employee>()
            .AsNoTracking()
            .Select(e => new { e.Id, e.ReportingManagerId })
            .ToListAsync(ct);
        var result = new Dictionary<int, int?>();
        foreach (var row in rows)
        {
            if (numberById.TryGetValue(row.Id, out var number))
            {
                result[number] =
                    row.ReportingManagerId is { } managerId
                    && numberById.TryGetValue(managerId, out var managerNumber)
                        ? managerNumber
                        : null;
            }
        }

        return result;
    }

    // SEED-40: category by r mod 3, the fixed title and field value, the amount formula, and the
    // dates: submitted WD−(15 + r mod 30), approved a working day later by the manager, paid two
    // working days after that by #2.
    private static ClaimSeed Further(int r, IReadOnlyDictionary<int, int?> managers)
    {
        var (category, title, value, receipt) = (r % 3) switch
        {
            0 => (Travel, "Client visit", new[] { "Client site" }, "receipt-generic.pdf"),
            1 => (Equipment, "Monitor arm", new[] { "DeskCo" }, "receipt-generic.pdf"),
            _ => (Meals, "Team breakfast", new[] { "3" }, "receipt-meal.png"),
        };
        var amount = 40 + (37 * r % 400) + (r % 100 / 100m);
        var submitted = 15 + (r % 30);
        return new ClaimSeed(
            $"seed-{r}",
            r,
            category,
            title,
            [new(title, amount, receipt)],
            value,
            submitted,
            ExpenseRequestStatus.Paid,
            Decider: managers.GetValueOrDefault(r) ?? 1,
            DecidedBack: submitted - 1,
            Payer: 2,
            PaidBack: submitted - 3
        );
    }

    private Dictionary<string, (Guid Id, List<Guid> Fields)> AddCategories(DemoSeedContext context)
    {
        (
            string Name,
            string Description,
            string Icon,
            TagColor Color,
            (string, CustomFieldType, bool)[] Fields
        )[] seeds =
        [
            (
                Travel,
                "Flights, trains, hotels and local transport for work trips.",
                "plane",
                TagColor.Blue,
                [
                    ("Destination", CustomFieldType.Text, true),
                    ("Trip purpose", CustomFieldType.Text, false),
                ]
            ),
            (
                Equipment,
                "Hardware and accessories for work.",
                "laptop",
                TagColor.Violet,
                [("Vendor", CustomFieldType.Text, true)]
            ),
            (
                Meals,
                "Team meals and client entertainment.",
                "utensils",
                TagColor.Amber,
                [("Attendees", CustomFieldType.Number, true)]
            ),
        ];
        var result = new Dictionary<string, (Guid, List<Guid>)>(StringComparer.Ordinal);
        foreach (var seed in seeds)
        {
            var category = new ExpenseCategory(seed.Name, seed.Description);
            category.Change(seed.Name, seed.Description, seed.Icon, seed.Color);
            db.Add(category);
            var fields = seed
                .Fields.Select(
                    (f, position) =>
                        new ExpenseCategoryField(category.Id, f.Item1, f.Item2, f.Item3, position)
                )
                .ToList();
            db.AddRange(fields);
            result[seed.Name] = (category.Id, [.. fields.Select(f => f.Id)]);
            context.Register($"expense-category:{Slug(seed.Name)}", category.Id);
        }

        return result;
    }

    private ExpenseRequest? AddClaim(
        DemoSeedContext context,
        DemoCalendar calendar,
        Dictionary<string, (Guid Id, List<Guid> Fields)> categories,
        ClaimSeed claim
    )
    {
        if (!TryPerson(context, claim.Number, out var owner))
        {
            return null;
        }

        var request = new ExpenseRequest(owner, claim.Title);
        var spentOn = calendar.Before(claim.SubmittedBack + 1);
        if (
            claim is { DecidedBack: { } decidedBack, Decider: { } deciderNumber }
            && TryPerson(context, deciderNumber, out var decider)
        )
        {
            var decidedAt = clock.ToInstant(calendar.Before(decidedBack), DecisionTime);
            if (claim.Rejection is { } reason)
            {
                request.Reject(decider, decidedAt, reason);
            }
            else
            {
                request.Approve(decider, decidedAt, null);
            }

            if (
                claim is { PaidBack: { } paidBack, Payer: { } payerNumber }
                && TryPerson(context, payerNumber, out var payer)
            )
            {
                request.MarkPaid(payer, clock.ToInstant(calendar.Before(paidBack), PaymentTime));
            }
        }

        db.Add(request);
        var (categoryId, fieldIds) = categories[claim.Category];
        foreach (var seed in claim.Items)
        {
            var item = new ExpenseItem(request.Id, categoryId, seed.Title, spentOn, seed.Amount);
            db.Add(item);
            foreach (var (fieldId, value) in fieldIds.Zip(claim.Values))
            {
                db.Add(new ExpenseItemFieldValue(item.Id, fieldId, value));
            }

            if (seed.Receipt is { } name && SampleFiles.Find($"sample/{name}") is { } sample)
            {
                db.Add(StoredFile.Sample(FileOwnerKind.ExpenseItemAttachment, item.Id, sample));
            }
        }

        context.Register($"expense-request:{claim.Key}", request.Id);
        return request;
    }

    private static bool TryPerson(DemoSeedContext context, int number, out Guid id)
    {
        try
        {
            id = context.Get($"employee:{number}");
            return true;
        }
        catch (KeyNotFoundException)
        {
            id = Guid.Empty;
            return false;
        }
    }

    private static string Slug(string name) => name.ToLowerInvariant().Replace(' ', '-');
}

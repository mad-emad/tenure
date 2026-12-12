using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation;

/// <summary>
/// Compensation's part of the demo story (09-demo.md §5.6, §5.7): the five salary components, four
/// of them on every person's pay structure (People's seed set the roster's basic salary), the two
/// loan types and loans LN1 to LN6 in every status. Dates come from <see cref="DemoCalendar"/>.
/// </summary>
public sealed class CompensationDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>
    /// After every person and their pay structure (API-41). The Demo module records this value in
    /// <c>DemoSeedOrder.cs</c>.
    /// </summary>
    public int Order => Demo.DemoSeedOrder.Compensation;

    private static readonly TimeOnly RequestTime = new(9, 0);
    private static readonly TimeOnly DecisionTime = new(10, 0);

    // Housing allowance by roster number (§5.6): the chief executive, the heads, directors and
    // VPs, and the leads. Everyone else has the transport allowance instead.
    private static readonly Dictionary<int, decimal> Housing = new()
    {
        [1] = 1_500m,
        [2] = 1_000m,
        [8] = 1_000m,
        [13] = 1_000m,
        [31] = 1_000m,
        [39] = 1_000m,
        [49] = 1_000m,
        [14] = 900m,
        [19] = 900m,
        [25] = 900m,
        [32] = 900m,
        [40] = 900m,
        [45] = 900m,
        [50] = 900m,
    };

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        // People's seed added the pay structures to this unit of work; save them so they can be read.
        await db.SaveChangesAsync(ct);
        SeedPay(context, await db.Set<PayStructure>().Select(p => p.EmployeeId).ToListAsync(ct));
        var loans = SeedLoans(context, new DemoCalendar(context.Today));
        await db.SaveChangesAsync(ct);

        // A loan's submission is its creation instant, which the save stamps as now; the story's
        // dates are written back as a change, which keeps them (LN1 to LN6, "requested").
        foreach (var (loan, requested) in loans)
        {
            db.Entry(loan).Property(nameof(Loan.CreatedAt)).CurrentValue = At(
                requested,
                RequestTime
            );
        }
    }

    private void SeedPay(DemoSeedContext context, List<Guid> everyone)
    {
        var housing = Component(
            context,
            "housing",
            "Housing allowance",
            SalaryComponentKind.Earning
        );
        var transport = Component(
            context,
            "transport",
            "Transport allowance",
            SalaryComponentKind.Earning
        );
        var pension = Component(
            context,
            "pension",
            "Pension contribution",
            SalaryComponentKind.Deduction
        );
        var health = Component(
            context,
            "health",
            "Health insurance",
            SalaryComponentKind.Deduction
        );
        var gym = Component(context, "gym", "Gym membership", SalaryComponentKind.Benefit);

        var housed = Housing.ToDictionary(h => context.Get($"employee:{h.Key}"), h => h.Value);
        foreach (var id in everyone)
        {
            db.AddRange(
                housed.TryGetValue(id, out var amount)
                    ? PayStructureComponent.Flat(id, housing.Id, amount)
                    : PayStructureComponent.Flat(id, transport.Id, 150m),
                PayStructureComponent.OfBasicSalary(id, pension.Id, 5m),
                PayStructureComponent.Flat(id, health.Id, 180m),
                PayStructureComponent.Flat(id, gym.Id, 40m)
            );
        }
    }

    private SalaryComponent Component(
        DemoSeedContext context,
        string key,
        string name,
        SalaryComponentKind kind
    )
    {
        var component = new SalaryComponent(name, "", kind);
        db.Add(component);
        context.Register($"salary-component:{key}", component.Id);
        return component;
    }

    // §5.7. A date given as T−n is moved back to a working day; WD−n is one already.
    private List<(Loan Loan, DateOnly Requested)> SeedLoans(
        DemoSeedContext context,
        DemoCalendar calendar
    )
    {
        var advance = new LoanType("Salary advance", "Part of next month's salary, paid early.");
        var personal = new LoanType("Personal loan", "A loan for a personal expense.");
        db.AddRange(advance, personal);
        context.Register("loan-type:salary-advance", advance.Id);
        context.Register("loan-type:personal", personal.Id);

        Guid Person(int number) => context.Get($"employee:{number}");
        DateOnly Back(int days) => calendar.OnOrBefore(context.Today.AddDays(-days));
        var amara = Person(2);

        var ln1 = new Loan(Person(48), advance.Id, 1_200m, "Moving costs");

        var ln2 = new Loan(Person(53), personal.Id, 4_000m, "Car repair after an accident");
        ln2.Approve(amara, At(calendar.Before(5), DecisionTime), null);

        var ln3 = new Loan(Person(15), advance.Id, 1_500m, "Deposit for a new flat");
        ln3.Approve(amara, At(calendar.Before(15), DecisionTime), null);
        ln3.MarkPaidOut(amara, calendar.Before(12), false);

        // An Admin's own loan is decided by another Admin.
        var ln4 = new Loan(amara, personal.Id, 6_000m, "Home renovation");
        ln4.Approve(Person(1), At(Back(198), DecisionTime), null);
        ln4.MarkPaidOut(Person(1), Back(195), false);

        var ln5 = new Loan(Person(14), personal.Id, 3_000m, "Family wedding");
        ln5.Approve(amara, At(Back(318), DecisionTime), null);
        ln5.MarkPaidOut(amara, Back(315), false);
        ln5.MarkCompleted(amara, calendar.Before(35), false);

        var ln6 = new Loan(Person(54), advance.Id, 2_500m, "Furniture for a new home");
        ln6.Reject(
            amara,
            At(calendar.Before(18), DecisionTime),
            "Above the salary-advance limit for your length of service."
        );

        List<(string Key, Loan Loan, DateOnly Requested)> loans =
        [
            ("LN1", ln1, calendar.Before(3)),
            ("LN2", ln2, calendar.Before(9)),
            ("LN3", ln3, calendar.Before(17)),
            ("LN4", ln4, Back(200)),
            ("LN5", ln5, Back(320)),
            ("LN6", ln6, calendar.Before(20)),
        ];
        foreach (var (key, loan, _) in loans)
        {
            db.Add(loan);
            context.Register($"loan:{key}", loan.Id);
        }

        return [.. loans.Select(l => (l.Loan, l.Requested))];
    }

    private DateTimeOffset At(DateOnly date, TimeOnly time) => clock.ToInstant(date, time);
}

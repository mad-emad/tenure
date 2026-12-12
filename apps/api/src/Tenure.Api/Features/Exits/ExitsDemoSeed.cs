using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Exits;

/// <summary>
/// Exits' part of the demo story (09-demo.md §5.12, SEED-62): requests X1 to X4 across all four
/// Admin tabs (Waiting, In exit process, Exited, Rejected), plus #46 Grace's withdrawn-resignation
/// audit trail events.
/// </summary>
public sealed class ExitsDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>After Hiring (900) and every person (API-41).</summary>
    public int Order => Demo.DemoSeedOrder.Exits;

    private static readonly TimeOnly SubmissionTime = new(9, 30);
    private static readonly TimeOnly DecisionTime = new(14, 0);
    private static readonly int[] RosterNumbers = [2, 43, 44, 46, 47, 52];

    private sealed record SeedState(
        DemoSeedContext Context,
        DemoCalendar Calendar,
        Guid AmaraId,
        string AmaraName,
        Dictionary<Guid, Employee> People,
        List<(ExitRequest Request, DateOnly SubmittedOn)> Submissions
    );

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var ids = RosterNumbers.Select(n => context.Get($"employee:{n}")).ToArray();
        var people = await LoadPeopleAsync(ids, ct);
        var amaraId = context.Get("employee:2");
        var state = new SeedState(
            context,
            new DemoCalendar(context.Today),
            amaraId,
            people[amaraId].Name,
            people,
            []
        );

        SeedWaitingAndApproved(state);
        SeedPastExit(state);
        SeedRejectedAndWithdrawn(state);

        await db.SaveChangesAsync(ct);
        await BackdateAsync(state.Submissions, ct);
    }

    private void SeedWaitingAndApproved(SeedState s)
    {
        var cal = s.Calendar;
        var bogdanId = s.Context.Get("employee:43");
        var ethanId = s.Context.Get("employee:47");

        // X1: #43 Bogdan — Waiting resignation, filed WD-2, last day WD+20.
        AddRequest(
            s,
            "exit-request:x1",
            new ExitRequest(
                bogdanId,
                bogdanId,
                ExitKind.Resignation,
                cal.After(20),
                "Relocating abroad",
                false
            ),
            cal.Before(2)
        );

        // X2: #47 Ethan — Approved resignation, filed WD-17, approved WD-15 by #2, last day WD+5.
        var x2Date = cal.Before(15);
        var x2At = At(x2Date, DecisionTime);
        var x2 = new ExitRequest(
            ethanId,
            ethanId,
            ExitKind.Resignation,
            s.People[ethanId].EndDate ?? cal.After(5),
            "Moving to a role closer to family.",
            false
        );
        x2.Approve(s.AmaraId, x2At, x2Date, "Handover scheduled with support lead.");
        AddRequest(s, "exit-request:x2", x2, cal.Before(17));
        AddAudit(
            x2At,
            s.AmaraId,
            s.AmaraName,
            ActivityAction.Approved,
            x2.Id,
            s.People[ethanId].Name
        );
    }

    private void SeedPastExit(SeedState s)
    {
        var cal = s.Calendar;
        var pedroId = s.Context.Get("employee:52");
        // X3: #52 Pedro — Approved resignation, filed T-70, approved T-68 by #2, ended T-35.
        var x3Date = s.Context.Today.AddDays(-68);
        var x3At = At(x3Date, DecisionTime);
        var x3 = new ExitRequest(
            pedroId,
            pedroId,
            ExitKind.Resignation,
            s.People[pedroId].EndDate ?? cal.OnOrBefore(s.Context.Today.AddDays(-35)),
            "Starting a master's degree.",
            false
        );
        x3.Approve(s.AmaraId, x3At, x3Date, "Wishing you all the best.");
        AddRequest(s, "exit-request:x3", x3, s.Context.Today.AddDays(-70));
        AddAudit(
            x3At,
            s.AmaraId,
            s.AmaraName,
            ActivityAction.Approved,
            x3.Id,
            s.People[pedroId].Name
        );
    }

    private void SeedRejectedAndWithdrawn(SeedState s)
    {
        var cal = s.Calendar;
        var nadiaId = s.Context.Get("employee:44");
        var graceId = s.Context.Get("employee:46");

        // X4: #44 Nadia — Rejected resignation, filed WD-30, rejected WD-28 by #2.
        var x4At = At(cal.Before(28), DecisionTime);
        const string x4Note =
            "Talked it through with Nadia and her lead: she stays and moves to the enterprise accounts team.";
        var x4 = new ExitRequest(
            nadiaId,
            nadiaId,
            ExitKind.Resignation,
            cal.After(15),
            "Offer from another company",
            false
        );
        x4.Reject(s.AmaraId, x4At, x4Note);
        AddRequest(s, "exit-request:x4", x4, cal.Before(30));
        AddAudit(
            x4At,
            s.AmaraId,
            s.AmaraName,
            ActivityAction.Rejected,
            x4.Id,
            s.People[nadiaId].Name,
            x4Note
        );

        // SEED-62: #46 Grace's withdrawn resignation (deleted on withdraw; only two audit events remain).
        var graceExitId = Guid.CreateVersion7();
        var graceName = s.People[graceId].Name;
        AddAudit(
            At(cal.Before(30), SubmissionTime),
            graceId,
            graceName,
            ActivityAction.Created,
            graceExitId,
            graceName
        );
        AddAudit(
            At(cal.Before(25), DecisionTime),
            graceId,
            graceName,
            ActivityAction.Withdrawn,
            graceExitId,
            graceName
        );
    }

    private void AddRequest(SeedState s, string key, ExitRequest request, DateOnly submittedOn)
    {
        db.Add(request);
        s.Context.Register(key, request.Id);
        s.Submissions.Add((request, submittedOn));
    }

    private async Task BackdateAsync(
        List<(ExitRequest Request, DateOnly SubmittedOn)> submissions,
        CancellationToken ct
    )
    {
        foreach (var (request, submittedOn) in submissions)
        {
            db.Entry(request).Property(row => row.CreatedAt).CurrentValue = new[]
            {
                At(submittedOn, SubmissionTime),
                clock.Now,
                request.DecidedAt ?? clock.Now,
            }.Min();
        }

        await db.SaveChangesAsync(ct);
    }

    private void AddAudit(
        DateTimeOffset occurredAt,
        Guid actorId,
        string actorName,
        ActivityAction action,
        Guid entityId,
        string entityLabel,
        string note = ""
    ) =>
        db.Add(
            new AuditEvent(
                occurredAt,
                actorId,
                actorName,
                ActivityLog.ActionCode(nameof(ExitRequest), action),
                nameof(ExitRequest),
                entityId,
                entityLabel,
                null,
                note
            )
        );

    private DateTimeOffset At(DateOnly date, TimeOnly time)
    {
        var instant = clock.ToInstant(date, time);
        return instant <= clock.Now ? instant : clock.Now;
    }

    private async Task<Dictionary<Guid, Employee>> LoadPeopleAsync(Guid[] ids, CancellationToken ct)
    {
        var saved = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => ids.Contains(e.Id))
            .ToListAsync(ct);
        return saved
            .Concat(
                db.ChangeTracker.Entries<Employee>()
                    .Where(entry =>
                        entry.State == EntityState.Added && ids.Contains(entry.Entity.Id)
                    )
                    .Select(entry => entry.Entity)
            )
            .GroupBy(e => e.Id)
            .ToDictionary(g => g.Key, g => g.First());
    }
}

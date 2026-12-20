using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Hiring;

/// <summary>
/// Hiring's part of the demo story (09-demo.md §5.11, SEED-62): candidates CA1 to CA5, CA1's four
/// tasks including Mateo's open Team interview, offers for CA2–CA5 (released, hired, accepted and
/// expired), and the seeded audit events for every decision.
/// </summary>
public sealed class HiringDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>After Organization (100) and People (200) (API-41).</summary>
    public int Order => Demo.DemoSeedOrder.Hiring;

    private static readonly TimeOnly Morning = new(9, 30);
    private static readonly TimeOnly ReleaseTime = new(11, 0);
    private static readonly TimeOnly AnswerTime = new(15, 0);

    private sealed record SeedState(
        DemoSeedContext Context,
        DemoCalendar Calendar,
        Guid LinaId,
        string LinaName,
        SampleFile? OfferSample,
        List<(Candidate Candidate, DateOnly CreatedOn)> Candidates,
        List<(CandidateTask Task, DateOnly CreatedOn)> Tasks,
        List<(JobOffer Offer, DateOnly CreatedOn)> Offers
    );

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var linaId = context.Get("employee:2");
        var thandiweId = context.Get("employee:28");
        var people = await LoadPeopleAsync([linaId, thandiweId], ct);
        var thandiweEmail = await LoadAccountEmailAsync(thandiweId, ct);

        var state = new SeedState(
            context,
            new DemoCalendar(context.Today),
            linaId,
            people[linaId].Name,
            SampleFiles.Find("sample/offer-letter.pdf"),
            [],
            [],
            []
        );

        SeedCa1(state);
        SeedCa2(state);
        SeedCa3(state, people[thandiweId], thandiweEmail);
        SeedCa4(state);
        SeedCa5(state);

        await db.SaveChangesAsync(ct);
        await BackdateAsync(state, ct);
    }

    private void SeedCa1(SeedState s)
    {
        var cal = s.Calendar;
        var ca1 = AddCandidate(
            s,
            "candidate:ca1",
            new Candidate(
                "Sebastián Herrera",
                "sebastian.herrera@example.com",
                "+1-555-0141",
                "Backend Engineer, Platform",
                s.Context.Get("department:engineering")
            ),
            cal.Before(12)
        );
        var isabelaId = s.Context.Get("employee:4");
        var mateoId = s.Context.Get("employee:14");

        AddTask(
            s,
            ca1.Id,
            "Phone screen",
            "Initial conversation on platform engineering experience and role expectations.",
            cal.Before(10),
            cal.Before(8),
            isabelaId,
            passedFeedback: "Clear communication and solid background in distributed backend services."
        );
        AddTask(
            s,
            ca1.Id,
            "Technical interview",
            "Walkthrough of API design, data modelling and reliability trade-offs.",
            cal.Before(6),
            cal.Before(3),
            isabelaId,
            passedFeedback: "Strong SQL and concurrency instincts; handled edge cases methodically."
        );
        var team = AddTask(
            s,
            ca1.Id,
            "Team interview",
            "Meet the Platform engineering team to discuss day-to-day collaboration.",
            cal.Before(3),
            cal.After(2),
            mateoId
        );
        s.Context.Register("candidate-task:ca1-team-interview", team.Id);
        AddTask(
            s,
            ca1.Id,
            "Reference check",
            "Speak with two recent engineering leads.",
            cal.Before(1),
            cal.After(5),
            isabelaId
        );
    }

    private CandidateTask AddTask(
        SeedState s,
        Guid candidateId,
        string name,
        string description,
        DateOnly startsOn,
        DateOnly endsOn,
        Guid providerId,
        string? passedFeedback = null
    )
    {
        var task = new CandidateTask(candidateId, name, description, startsOn, endsOn, providerId);
        if (passedFeedback is not null)
        {
            task.RecordFeedback(CandidateTaskStatus.Passed, passedFeedback);
        }

        db.Add(task);
        s.Tasks.Add((task, startsOn));
        return task;
    }

    private void SeedCa2(SeedState s)
    {
        var cal = s.Calendar;
        var support = s.Context.Get("department:customer-support");
        var ca2 = AddCandidate(
            s,
            "candidate:ca2",
            new Candidate(
                "Noor Al-Sayed",
                "noor.alsayed@example.com",
                "+44-20-7946-0192",
                "Support Specialist",
                support
            ),
            cal.Before(9)
        );
        var releaseDate = cal.Before(2);
        var releaseAt = At(releaseDate, ReleaseTime);
        var offer = new JobOffer(
            ca2.Id,
            "Support Specialist",
            s.Context.Get("company:intl"),
            support,
            cal.After(15),
            cal.After(5)
        );
        offer.SetPay(4900m, PaymentMethod.BankTransfer);
        offer.Release(s.LinaId, releaseAt, releaseDate);
        AddOffer(s, "job-offer:ca2", offer, cal.Before(4));
        AddAudit(releaseAt, s, nameof(JobOffer), ActivityAction.Released, offer.Id, ca2.Name);
    }

    private void SeedCa3(SeedState s, Employee thandiwe, string email)
    {
        var cal = s.Calendar;
        var engineering = s.Context.Get("department:engineering");
        var ca3 = new Candidate(
            thandiwe.Name,
            email,
            "+1-555-0128",
            "Data Analyst",
            thandiwe.DepartmentId ?? engineering
        );
        ca3.MarkHired(thandiwe.Id);
        AddCandidate(s, "candidate:ca3", ca3, cal.Before(18));

        var releaseDate = cal.Before(12);
        var acceptDate = cal.Before(10);
        var releaseAt = At(releaseDate, ReleaseTime);
        var acceptAt = At(acceptDate, AnswerTime);
        var hireAt = At(cal.Before(9), ReleaseTime);
        var validUntil = thandiwe.JoiningDate >= acceptDate ? thandiwe.JoiningDate : acceptDate;
        var joiningDate = thandiwe.JoiningDate >= validUntil ? thandiwe.JoiningDate : validUntil;

        var offer = new JobOffer(
            ca3.Id,
            "Data Analyst",
            thandiwe.CompanyId,
            thandiwe.DepartmentId ?? engineering,
            joiningDate,
            validUntil
        );
        offer.SetPay(6200m, PaymentMethod.BankTransfer);
        offer.Release(s.LinaId, releaseAt, releaseDate);
        offer.RecordAnswer(true, s.LinaId, acceptAt, acceptDate, null);
        AddOffer(s, "job-offer:ca3", offer, cal.Before(14));
        AddAudit(releaseAt, s, nameof(JobOffer), ActivityAction.Released, offer.Id, ca3.Name);
        AddAudit(acceptAt, s, nameof(JobOffer), ActivityAction.Accepted, offer.Id, ca3.Name);
        AddAudit(
            hireAt,
            s,
            nameof(Candidate),
            ActivityAction.Hired,
            ca3.Id,
            ca3.Name,
            $"Hired as employee {thandiwe.EmployeeNumber}"
        );
    }

    private void SeedCa4(SeedState s)
    {
        var cal = s.Calendar;
        var sales = s.Context.Get("department:sales");
        var ca4 = AddCandidate(
            s,
            "candidate:ca4",
            new Candidate(
                "Hana Kobayashi",
                "hana.kobayashi@example.com",
                "+1-555-0144",
                "Account Executive",
                sales
            ),
            cal.Before(11)
        );
        var releaseDate = cal.Before(6);
        var acceptDate = cal.Before(3);
        var releaseAt = At(releaseDate, ReleaseTime);
        var acceptAt = At(acceptDate, AnswerTime);

        var offer = new JobOffer(
            ca4.Id,
            "Account Executive",
            s.Context.Get("company:inc"),
            sales,
            cal.After(12),
            cal.After(2)
        );
        offer.SetPay(6300m, PaymentMethod.BankTransfer);
        offer.Release(s.LinaId, releaseAt, releaseDate);
        offer.RecordAnswer(true, s.LinaId, acceptAt, acceptDate, null);
        AddOffer(s, "job-offer:ca4", offer, cal.Before(8));
        AddAudit(releaseAt, s, nameof(JobOffer), ActivityAction.Released, offer.Id, ca4.Name);
        AddAudit(acceptAt, s, nameof(JobOffer), ActivityAction.Accepted, offer.Id, ca4.Name);
    }

    private void SeedCa5(SeedState s)
    {
        var cal = s.Calendar;
        var support = s.Context.Get("department:customer-support");
        var ca5 = AddCandidate(
            s,
            "candidate:ca5",
            new Candidate(
                "Matej Horvat",
                "matej.horvat@example.com",
                "+44-20-7946-0195",
                "Support Specialist",
                support
            ),
            cal.Before(15)
        );
        var releaseDate = cal.Before(12);
        var releaseAt = At(releaseDate, ReleaseTime);

        var offer = new JobOffer(
            ca5.Id,
            "Support Specialist",
            s.Context.Get("company:intl"),
            support,
            cal.After(10),
            cal.Before(2)
        );
        offer.SetPay(4700m, PaymentMethod.BankTransfer);
        offer.Release(s.LinaId, releaseAt, releaseDate);
        AddOffer(s, "job-offer:ca5", offer, cal.Before(13));
        AddAudit(releaseAt, s, nameof(JobOffer), ActivityAction.Released, offer.Id, ca5.Name);
    }

    private async Task BackdateAsync(SeedState s, CancellationToken ct)
    {
        // The insert stamps CreatedAt with now. Backdate so creation precedes later events (SEED-06, X-06).
        foreach (var (candidate, createdOn) in s.Candidates)
        {
            db.Entry(candidate).Property(row => row.CreatedAt).CurrentValue = At(
                createdOn,
                Morning
            );
        }

        foreach (var (task, createdOn) in s.Tasks)
        {
            db.Entry(task).Property(row => row.CreatedAt).CurrentValue = At(createdOn, Morning);
        }

        foreach (var (offer, createdOn) in s.Offers)
        {
            var createdAt = new[]
            {
                At(createdOn, Morning),
                offer.ReleasedAt ?? clock.Now,
                offer.RespondedAt ?? clock.Now,
            }.Min();
            db.Entry(offer).Property(row => row.CreatedAt).CurrentValue = createdAt;
        }

        await db.SaveChangesAsync(ct);
    }

    private Candidate AddCandidate(SeedState s, string key, Candidate candidate, DateOnly createdOn)
    {
        db.Add(candidate);
        s.Context.Register(key, candidate.Id);
        s.Candidates.Add((candidate, createdOn));
        return candidate;
    }

    private void AddOffer(SeedState s, string key, JobOffer offer, DateOnly createdOn)
    {
        db.Add(offer);
        s.Context.Register(key, offer.Id);
        s.Offers.Add((offer, createdOn));
        if (s.OfferSample is not null)
        {
            db.Add(StoredFile.Sample(FileOwnerKind.JobOfferDocument, offer.Id, s.OfferSample));
        }
    }

    private void AddAudit(
        DateTimeOffset occurredAt,
        SeedState s,
        string entityType,
        ActivityAction action,
        Guid entityId,
        string entityLabel,
        string note = ""
    ) =>
        db.Add(
            new AuditEvent(
                occurredAt,
                s.LinaId,
                s.LinaName,
                ActivityLog.ActionCode(entityType, action),
                entityType,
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

    private async Task<string> LoadAccountEmailAsync(Guid employeeId, CancellationToken ct)
    {
        var pending = db
            .ChangeTracker.Entries<Account>()
            .FirstOrDefault(e => e.Entity.Id == employeeId)
            ?.Entity.Email;
        if (pending is not null)
        {
            return pending;
        }

        return await db.Set<Account>()
            .AsNoTracking()
            .Where(a => a.Id == employeeId)
            .Select(a => a.Email!) // an account always has its sign-in email (Account.ChangeEmail)
            .SingleAsync(ct);
    }
}

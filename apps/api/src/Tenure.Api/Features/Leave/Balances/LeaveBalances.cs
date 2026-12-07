using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Leave.Balances;

/// <summary>A person named on a leave record or a balance.</summary>
public sealed record LeaveEmployee(Guid Id, string Name);

/// <summary>A policy as the person in its scope sees it (LEAVE-04): its name, type and terms.</summary>
public sealed record LeavePolicySummary(
    Guid Id,
    string Name,
    string Description,
    TagColor Color,
    LeavePolicyType Type,
    decimal? EntitlementDays,
    AccrualFrequency? AccrualFrequency,
    GrantTiming? GrantTiming,
    ResetFrequency? ResetFrequency,
    decimal? CarryForwardDays,
    DateOnly ValidFrom,
    DateOnly? ValidUntil
)
{
    public static LeavePolicySummary From(LeavePolicy p) =>
        new(
            p.Id,
            p.Name,
            p.Description,
            p.Color,
            p.Type,
            p.EntitlementDays,
            p.AccrualFrequency,
            p.GrantTiming,
            p.ResetFrequency,
            p.CarryForwardDays,
            p.ValidFrom,
            p.ValidUntil
        );
}

/// <summary>One line of a balance's history (LEAVE-35); an adjustment carries its reason.</summary>
public sealed record LeaveHistoryLine(
    DateOnly Date,
    LeaveLedgerKind Kind,
    decimal Amount,
    decimal Balance,
    Guid? RequestId,
    string Note
);

/// <summary>
/// A policy the person is in scope of, with the figures and history of its balance for a paid
/// policy (LEAVE-34, LEAVE-35); an unpaid policy has none (LEAVE-03).
/// </summary>
public sealed record LeavePolicyBalance(
    LeavePolicySummary Policy,
    LeaveBalanceFigures? Figures,
    IReadOnlyList<LeaveHistoryLine> History
);

/// <summary>Balances of the policies a person is in scope of now (LEAVE-12, LEAVE-34).</summary>
public static class LeaveBalances
{
    /// <summary>Every policy, for scope checks in memory: an organization has a handful.</summary>
    public static async Task<IReadOnlyList<LeavePolicy>> PoliciesAsync(
        AppDbContext db,
        CancellationToken ct
    ) =>
        await db.Set<LeavePolicy>()
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .ToListAsync(ct);

    /// <summary>LEAVE-11: the policies whose audience holds the person now.</summary>
    public static IReadOnlyList<LeavePolicy> InScope(
        IEnumerable<LeavePolicy> policies,
        LeavePerson person
    ) =>
        [
            .. policies.Where(p =>
                LeaveRules.InScope(
                    p.AudienceScope,
                    p.AudienceIds,
                    person.Id,
                    person.CompanyId,
                    person.DepartmentId
                )
            ),
        ];

    /// <summary>
    /// The balance of each policy for today, with the history of today's leave year up to today
    /// (LEAVE-34, LEAVE-35).
    /// </summary>
    public static IReadOnlyList<LeavePolicyBalance> For(
        PersonLeave leave,
        IEnumerable<LeavePolicy> policies,
        DateOnly today
    ) =>
        [
            .. policies.Select(policy =>
                PolicyTerms.Of(policy) is { } terms
                    ? Paid(leave, policy, terms, today)
                    : new LeavePolicyBalance(LeavePolicySummary.From(policy), null, [])
            ),
        ];

    private static LeavePolicyBalance Paid(
        PersonLeave leave,
        LeavePolicy policy,
        PolicyTerms terms,
        DateOnly today
    )
    {
        var days = leave.LiveDays(policy.Id);
        var statement = leave.Statement(policy.Id);
        var reason = leave.Adjustments.TryGetValue(policy.Id, out var adjustment)
            ? adjustment.Reason
            : "";
        var newYear = new DateOnly(today.Year, 1, 1);
        var history = LeaveRules
            .Ledger(terms, leave.Person.Employment, statement, days, today, withWaiting: false)
            .Where(e => e.Date >= newYear)
            .Select(e => new LeaveHistoryLine(
                e.Date,
                e.Kind,
                e.Amount,
                e.Balance,
                e.RequestId,
                e.Kind == LeaveLedgerKind.Adjustment ? reason : ""
            ))
            .ToList();
        return new LeavePolicyBalance(
            LeavePolicySummary.From(policy),
            LeaveRules.Figures(terms, leave.Person.Employment, statement, days, today),
            history
        );
    }
}

using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.LeavePolicies;

/// <summary>A company, department or person an audience names, with its name for the form.</summary>
public sealed record AudienceMember(Guid Id, string Name);

/// <summary>
/// One leave policy as reading, creating and editing it return it. <see cref="TypeLocked"/> says
/// the policy has requests or adjustments, so its type can no longer change (LEAVE-05).
/// </summary>
public sealed record PolicyResponse(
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
    int WaitingPeriodValue,
    WaitingPeriodUnit WaitingPeriodUnit,
    DateOnly ValidFrom,
    DateOnly? ValidUntil,
    AudienceScope AudienceScope,
    IReadOnlyList<AudienceMember> Audience,
    bool TypeLocked
)
{
    public static async Task<PolicyResponse> LoadAsync(
        AppDbContext db,
        LeavePolicy p,
        CancellationToken ct
    )
    {
        var ids = p.AudienceIds;
        var members = p.AudienceScope switch
        {
            AudienceScope.Company => await db.Set<Company>()
                .Where(c => ids.Contains(c.Id))
                .Select(c => new AudienceMember(c.Id, c.Name))
                .ToListAsync(ct),
            AudienceScope.Department => await db.Set<Department>()
                .Where(d => ids.Contains(d.Id))
                .Select(d => new AudienceMember(d.Id, d.Name))
                .ToListAsync(ct),
            AudienceScope.Employees => await db.Set<Employee>()
                .Where(e => ids.Contains(e.Id))
                .Select(e => new AudienceMember(e.Id, e.Name))
                .ToListAsync(ct),
            _ => [],
        };
        return new PolicyResponse(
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
            p.WaitingPeriodValue,
            p.WaitingPeriodUnit,
            p.ValidFrom,
            p.ValidUntil,
            p.AudienceScope,
            [.. members.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)],
            await IsInUseAsync(db, p.Id, ct)
        );
    }

    /// <summary>LEAVE-05, LEAVE-06: a request in any status or an adjustment names the policy.</summary>
    public static async Task<bool> IsInUseAsync(AppDbContext db, Guid id, CancellationToken ct) =>
        await db.Set<LeaveRequest>().AnyAsync(r => r.LeavePolicyId == id, ct)
        || await db.Set<LeaveBalanceAdjustment>().AnyAsync(a => a.LeavePolicyId == id, ct);
}

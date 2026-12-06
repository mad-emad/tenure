using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Leave.Domain;

/// <summary>
/// A kind of leave and how it is granted (03-data-model.md DM-80). Balances are computed, never
/// stored (DM-84); the leave year is the calendar year.
/// </summary>
public sealed class LeavePolicy : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const decimal MaxEntitlementDays = 366m;

    private LeavePolicy() { } // for EF Core

    private LeavePolicy(string name, LeavePolicyType type, DateOnly validFrom)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Type = type;
        ValidFrom = validFrom;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public TagColor Color { get; private set; } = TagColor.Blue;
    public LeavePolicyType Type { get; private set; }

    // Set for a Paid policy only (ck_leave_policies_type_fields).
    public decimal? EntitlementDays { get; private set; }
    public AccrualFrequency? AccrualFrequency { get; private set; }
    public GrantTiming? GrantTiming { get; private set; }
    public ResetFrequency? ResetFrequency { get; private set; }

    /// <summary>Most days kept at a yearly reset; null keeps none.</summary>
    public decimal? CarryForwardDays { get; private set; }

    public int WaitingPeriodValue { get; private set; }
    public WaitingPeriodUnit WaitingPeriodUnit { get; private set; } = WaitingPeriodUnit.Days;
    public DateOnly ValidFrom { get; private set; }

    /// <summary>Null means open-ended; a policy in use is retired by setting it.</summary>
    public DateOnly? ValidUntil { get; private set; }

    public AudienceScope AudienceScope { get; private set; } = AudienceScope.Everyone;

    /// <summary>The companies, departments or employees the scope names; empty for Everyone.</summary>
    public Guid[] AudienceIds { get; private set; } = [];

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public static LeavePolicy Paid(
        string name,
        DateOnly validFrom,
        decimal entitlementDays,
        AccrualFrequency accrualFrequency,
        GrantTiming grantTiming,
        ResetFrequency resetFrequency
    ) =>
        new(name, LeavePolicyType.Paid, validFrom)
        {
            EntitlementDays = entitlementDays,
            AccrualFrequency = accrualFrequency,
            GrantTiming = grantTiming,
            ResetFrequency = resetFrequency,
        };

    public static LeavePolicy Unpaid(string name, DateOnly validFrom) =>
        new(name, LeavePolicyType.Unpaid, validFrom);
}

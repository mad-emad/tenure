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

    /// <summary>A new policy with the fields of the create form.</summary>
    public static LeavePolicy Create(LeavePolicySettings settings)
    {
        var policy = new LeavePolicy(settings.Name, settings.Type, settings.ValidFrom);
        policy.Change(settings);
        return policy;
    }

    /// <summary>
    /// Sets every editable field (LEAVE-01, LEAVE-02). The paid terms are kept only for a Paid
    /// policy and the cap only with a yearly reset, as the type check of DM-80 requires; the
    /// handler refuses a type change of a policy in use (LEAVE-05).
    /// </summary>
    public void Change(LeavePolicySettings settings)
    {
        var paid = settings.Type == LeavePolicyType.Paid;
        Name = settings.Name;
        Description = settings.Description;
        Color = settings.Color;
        Type = settings.Type;
        EntitlementDays = paid ? settings.EntitlementDays : null;
        AccrualFrequency = paid ? settings.AccrualFrequency : null;
        GrantTiming = paid ? settings.GrantTiming : null;
        ResetFrequency = paid ? settings.ResetFrequency : null;
        CarryForwardDays =
            paid && settings.ResetFrequency == Domain.ResetFrequency.Yearly
                ? settings.CarryForwardDays
                : null;
        WaitingPeriodValue = settings.WaitingPeriodValue;
        WaitingPeriodUnit = settings.WaitingPeriodUnit;
        ValidFrom = settings.ValidFrom;
        ValidUntil = settings.ValidUntil;
        AudienceScope = settings.AudienceScope;
        AudienceIds = settings.AudienceScope == AudienceScope.Everyone ? [] : settings.AudienceIds;
    }
}

/// <summary>The editable fields of a leave policy, as the create and edit forms send them.</summary>
public sealed record LeavePolicySettings(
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
    Guid[] AudienceIds
);

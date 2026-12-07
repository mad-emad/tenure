using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.LeavePolicies;

/// <summary>The fields of a leave policy as creating and editing take them (02-rules/leave.md LEAVE-01, LEAVE-02, LEAVE-10).</summary>
public sealed record PolicyRequest
{
    public const int MaxWaitingPeriod = 999;
    public const int MaxAudienceIds = 500;

    [Required, StringLength(LeavePolicy.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(LeavePolicy.DescriptionMaxLength)]
    public string? Description
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [Required]
    public required TagColor? Color { get; init; }

    [Required]
    public required LeavePolicyType? Type { get; init; }

    /// <summary>Paid only: days per leave year, more than 0 and at most 366, two decimals.</summary>
    public decimal? EntitlementDays { get; init; }

    /// <summary>Paid only; required for a paid policy.</summary>
    public AccrualFrequency? AccrualFrequency { get; init; }

    /// <summary>Paid only; <c>startOfPeriod</c> when left out.</summary>
    public GrantTiming? GrantTiming { get; init; }

    /// <summary>Paid only; <c>yearly</c> when left out.</summary>
    public ResetFrequency? ResetFrequency { get; init; }

    /// <summary>Paid with a yearly reset only: 0 to 366 days, two decimals; empty keeps none.</summary>
    public decimal? CarryForwardDays { get; init; }

    [Range(0, MaxWaitingPeriod)]
    public int WaitingPeriodValue { get; init; }

    public WaitingPeriodUnit WaitingPeriodUnit { get; init; } = WaitingPeriodUnit.Days;

    [Required]
    public required DateOnly? ValidFrom { get; init; }

    /// <summary>Not before <see cref="ValidFrom"/>; empty is open-ended.</summary>
    public DateOnly? ValidUntil { get; init; }

    [Required]
    public required AudienceScope? AudienceScope { get; init; }

    /// <summary>The companies, departments or people the scope names; empty for everyone.</summary>
    [MaxLength(MaxAudienceIds)]
    public IReadOnlyList<Guid>? AudienceIds { get; init; }

    /// <summary>The cross-field checks of LEAVE-01, LEAVE-02 and LEAVE-10, as field errors (400).</summary>
    public void Validate()
    {
        if (ValidUntil < ValidFrom)
        {
            throw new InvalidRequestException(
                "validUntil",
                "The end of validity must not be before its start."
            );
        }

        var ids = AudienceIds ?? [];
        if (
            AudienceScope == Organization.Domain.AudienceScope.Everyone
                ? ids.Count > 0
                : ids.Count == 0
        )
        {
            throw new InvalidRequestException(
                "audienceIds",
                AudienceScope == Organization.Domain.AudienceScope.Everyone
                    ? "Everyone takes no list."
                    : "Choose at least one."
            );
        }

        if (Type == LeavePolicyType.Unpaid)
        {
            ValidateUnpaid();
        }
        else
        {
            ValidatePaid();
        }
    }

    /// <summary>The settings to store, with every audience id resolved in the organization (DM-160).</summary>
    internal async Task<LeavePolicySettings> ToSettingsAsync(AppDbContext db, CancellationToken ct)
    {
        var ids = (AudienceIds ?? []).Distinct().ToArray();
        switch (AudienceScope)
        {
            case Organization.Domain.AudienceScope.Company:
                await db.RequireReferencesAsync<Company>(ids, "audienceIds", ct);
                break;
            case Organization.Domain.AudienceScope.Department:
                await db.RequireReferencesAsync<Department>(ids, "audienceIds", ct);
                break;
            case Organization.Domain.AudienceScope.Employees:
                await db.RequireReferencesAsync<Employee>(ids, "audienceIds", ct);
                break;
        }

        var paid = Type == LeavePolicyType.Paid;
        return new LeavePolicySettings(
            Name,
            Description ?? "",
            Color!.Value,
            Type!.Value,
            paid ? EntitlementDays : null,
            paid ? AccrualFrequency : null,
            paid ? GrantTiming ?? Domain.GrantTiming.StartOfPeriod : null,
            paid ? ResetFrequency ?? Domain.ResetFrequency.Yearly : null,
            paid ? CarryForwardDays : null,
            WaitingPeriodValue,
            WaitingPeriodUnit,
            ValidFrom!.Value,
            ValidUntil,
            AudienceScope!.Value,
            ids
        );
    }

    // LEAVE-02: an unpaid policy has none of the paid fields.
    private void ValidateUnpaid()
    {
        (string Field, bool Sent)[] paidFields =
        [
            ("entitlementDays", EntitlementDays is not null),
            ("accrualFrequency", AccrualFrequency is not null),
            ("grantTiming", GrantTiming is not null),
            ("resetFrequency", ResetFrequency is not null),
            ("carryForwardDays", CarryForwardDays is not null),
        ];
        if (paidFields.FirstOrDefault(f => f.Sent) is { Field: { } field })
        {
            throw new InvalidRequestException(field, "An unpaid policy has no balance settings.");
        }
    }

    private void ValidatePaid()
    {
        if (
            EntitlementDays is not { } entitlement
            || entitlement <= 0
            || entitlement > LeavePolicy.MaxEntitlementDays
            || !LeaveRules.HasAtMostTwoDecimals(entitlement)
        )
        {
            throw new InvalidRequestException(
                "entitlementDays",
                "Enter more than 0 and at most 366 days, with at most two decimals."
            );
        }

        if (AccrualFrequency is null)
        {
            throw new InvalidRequestException("accrualFrequency", "Choose how days are granted.");
        }

        if (CarryForwardDays is not { } cap)
        {
            return;
        }

        if ((ResetFrequency ?? Domain.ResetFrequency.Yearly) != Domain.ResetFrequency.Yearly)
        {
            throw new InvalidRequestException(
                "carryForwardDays",
                "A carry-forward cap needs a yearly reset."
            );
        }

        if (
            cap < 0
            || cap > LeavePolicy.MaxEntitlementDays
            || !LeaveRules.HasAtMostTwoDecimals(cap)
        )
        {
            throw new InvalidRequestException(
                "carryForwardDays",
                "Enter 0 to 366 days, with at most two decimals."
            );
        }
    }
}

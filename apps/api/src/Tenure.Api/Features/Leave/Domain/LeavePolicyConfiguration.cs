using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Leave.Domain;

internal sealed class LeavePolicyConfiguration : IEntityTypeConfiguration<LeavePolicy>
{
    public void Configure(EntityTypeBuilder<LeavePolicy> builder)
    {
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder
            .Property(p => p.Name)
            .HasMaxLength(LeavePolicy.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(p => p.Description)
            .HasMaxLength(LeavePolicy.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.Property(p => p.Color).HasDefaultValue(TagColor.Blue).HasSentinel(TagColor.Blue);
        builder.Property(p => p.EntitlementDays).HasPrecision(5, 2);
        builder.Property(p => p.CarryForwardDays).HasPrecision(5, 2);
        builder.Property(p => p.WaitingPeriodValue).HasDefaultValue(0);
        builder
            .Property(p => p.WaitingPeriodUnit)
            .HasDefaultValue(WaitingPeriodUnit.Days)
            .HasSentinel(WaitingPeriodUnit.Days);
        builder
            .Property(p => p.AudienceScope)
            .HasDefaultValue(AudienceScope.Everyone)
            .HasSentinel(AudienceScope.Everyone);
        builder.PrimitiveCollection(p => p.AudienceIds).HasDefaultValueSql("'{}'");

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_leave_policies_type_fields",
                "(type = 'Paid' AND entitlement_days IS NOT NULL AND accrual_frequency IS NOT NULL AND grant_timing IS NOT NULL AND reset_frequency IS NOT NULL) OR (type = 'Unpaid' AND entitlement_days IS NULL AND accrual_frequency IS NULL AND grant_timing IS NULL AND reset_frequency IS NULL AND carry_forward_days IS NULL)"
            );
            t.HasCheckConstraint(
                "ck_leave_policies_entitlement",
                "entitlement_days IS NULL OR (entitlement_days > 0 AND entitlement_days <= 366)"
            );
            t.HasCheckConstraint(
                "ck_leave_policies_carry_forward",
                "carry_forward_days IS NULL OR (carry_forward_days >= 0 AND reset_frequency IS NOT NULL AND reset_frequency = 'Yearly')"
            );
            t.HasCheckConstraint("ck_leave_policies_waiting_period", "waiting_period_value >= 0");
            t.HasCheckConstraint(
                "ck_leave_policies_validity",
                "valid_until IS NULL OR valid_until >= valid_from"
            );
            t.HasCheckConstraint(
                "ck_leave_policies_audience",
                "(audience_scope = 'Everyone') = (cardinality(audience_ids) = 0)"
            );
        });

        builder.HasIndex(p => new { p.OrganizationId, p.Name }).IsUnique();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Organization.Domain;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.Name).HasMaxLength(Organization.NameMaxLength);
        builder.Property(o => o.TimeZone).HasMaxLength(Organization.TimeZoneMaxLength);
        builder.Property(o => o.Currency).HasMaxLength(3).IsFixedLength();
        builder
            .Property(o => o.EmployeeNumberPrefix)
            .HasMaxLength(Organization.EmployeeNumberPrefixMaxLength)
            .HasDefaultValue(Organization.DefaultEmployeeNumberPrefix);
        builder.Property(o => o.NextEmployeeNumber).HasDefaultValue(1);
        builder
            .Property(o => o.HeroText)
            .HasMaxLength(Organization.HeroTextMaxLength)
            .HasDefaultValue("");
        builder
            .Property(o => o.MissionText)
            .HasMaxLength(Organization.MissionTextMaxLength)
            .HasDefaultValue("");
        builder
            .Property(o => o.ValuesText)
            .HasMaxLength(Organization.ValuesTextMaxLength)
            .HasDefaultValue("");
        builder.Property(o => o.IsDemo).HasDefaultValue(false);
        builder.Property(o => o.DemoChangesUsed).HasDefaultValue(0);
        builder.Property(o => o.DemoStartKey).HasMaxLength(Organization.DemoStartKeyMaxLength);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_organizations_demo_fields",
                "(is_demo AND demo_expires_at IS NOT NULL AND demo_admin_id IS NOT NULL AND demo_team_lead_id IS NOT NULL AND demo_contributor_id IS NOT NULL) OR (NOT is_demo AND demo_expires_at IS NULL AND demo_admin_id IS NULL AND demo_team_lead_id IS NULL AND demo_contributor_id IS NULL AND demo_start_key IS NULL)"
            );
            t.HasCheckConstraint(
                "ck_organizations_next_employee_number",
                "next_employee_number >= 1"
            );
            t.HasCheckConstraint("ck_organizations_currency", "currency ~ '^[A-Z]{3}$'");
            t.HasCheckConstraint("ck_organizations_demo_changes_used", "demo_changes_used >= 0");
        });

        // At most one real organization per installation (DM-31).
        builder
            .HasIndex(o => o.IsDemo)
            .IsUnique()
            .HasFilter("NOT is_demo")
            .HasDatabaseName("ux_organizations_is_demo");
        builder
            .HasIndex(o => o.DemoExpiresAt)
            .HasFilter("is_demo")
            .HasDatabaseName("ix_organizations_demo_expires_at");
        builder
            .HasIndex(o => o.DemoStartKey)
            .IsUnique()
            .HasFilter("demo_start_key IS NOT NULL")
            .HasDatabaseName("ux_organizations_demo_start_key");
    }
}

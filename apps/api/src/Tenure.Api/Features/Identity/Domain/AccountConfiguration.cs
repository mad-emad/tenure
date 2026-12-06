using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Identity.Domain;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder
            .Property(a => a.Kind)
            .HasDefaultValue(AccountKind.Employee)
            .HasSentinel(AccountKind.Employee);
        builder.Property(a => a.HasCompensationPermission).HasDefaultValue(false);
        builder.Property(a => a.UserName).HasMaxLength(Account.EmailMaxLength).IsRequired();
        builder
            .Property(a => a.NormalizedUserName)
            .HasMaxLength(Account.EmailMaxLength)
            .IsRequired();
        builder.Property(a => a.Email).HasMaxLength(Account.EmailMaxLength).IsRequired();
        builder.Property(a => a.NormalizedEmail).HasMaxLength(Account.EmailMaxLength).IsRequired();
        builder.Property(a => a.EmailConfirmed).HasDefaultValue(false);
        builder.Property(a => a.SecurityStamp).IsRequired();
        builder.Property(a => a.ConcurrencyStamp).IsRequired();
        builder.Property(a => a.LockoutEnabled).HasDefaultValue(true).HasSentinel(true);
        builder.Property(a => a.AccessFailedCount).HasDefaultValue(0);

        builder
            .HasOne<Employee>()
            .WithOne()
            .HasForeignKey<Account>(a => a.Id)
            .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_accounts_compensation_permission_admin_only",
                "NOT has_compensation_permission OR kind = 'Admin'"
            );
            t.HasCheckConstraint("ck_accounts_user_name_is_email", "user_name = email");
        });

        // Unique per organization, replacing Identity's installation-wide indexes (DM-35).
        builder.HasIndex(a => new { a.OrganizationId, a.NormalizedEmail }).IsUnique();
        builder.HasIndex(a => new { a.OrganizationId, a.NormalizedUserName }).IsUnique();
    }
}

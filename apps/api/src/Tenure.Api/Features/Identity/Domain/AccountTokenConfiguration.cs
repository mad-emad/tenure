using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Identity.Domain;

internal sealed class AccountTokenConfiguration : IEntityTypeConfiguration<AccountToken>
{
    public void Configure(EntityTypeBuilder<AccountToken> builder)
    {
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.TokenHash).HasMaxLength(AccountToken.TokenHashLength);
        builder
            .HasOne<Account>()
            .WithMany()
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.ToTable(t =>
            t.HasCheckConstraint(
                "ck_account_tokens_used_or_revoked",
                "used_at IS NULL OR revoked_at IS NULL"
            )
        );

        // Looked up by hash before the organization is known (DM-25, SEC-24).
        builder.HasIndex(t => t.TokenHash).IsUnique();
        // At most one open token per person and purpose (DM-36).
        builder
            .HasIndex(t => new { t.AccountId, t.Purpose })
            .IsUnique()
            .HasFilter("used_at IS NULL AND revoked_at IS NULL")
            .HasDatabaseName("ux_account_tokens_account_id_purpose_open");
        // The filtered index above would replace the foreign-key index (DM-13).
        builder.HasIndex(t => t.AccountId, "ix_account_tokens_account_id");
    }
}

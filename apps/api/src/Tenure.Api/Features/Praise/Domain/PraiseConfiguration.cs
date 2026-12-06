using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Praise.Domain;

internal sealed class PraiseConfiguration : IEntityTypeConfiguration<Praise>
{
    public void Configure(EntityTypeBuilder<Praise> builder)
    {
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Message).HasMaxLength(Praise.MessageMaxLength);
        builder.HasOne<Employee>().WithMany().HasForeignKey(p => p.GiverId);
        builder.HasOne<Employee>().WithMany().HasForeignKey(p => p.RecipientId);
        // Nobody praises themselves (DM-135).
        builder.ToTable(t =>
            t.HasCheckConstraint("ck_praises_not_self", "giver_id <> recipient_id")
        );
        builder.HasIndex(p => new { p.RecipientId, p.CreatedAt }).IsDescending(false, true);
    }
}

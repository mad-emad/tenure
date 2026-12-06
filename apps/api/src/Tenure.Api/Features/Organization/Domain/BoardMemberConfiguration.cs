using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Organization.Domain;

internal sealed class BoardMemberConfiguration : IEntityTypeConfiguration<BoardMember>
{
    public void Configure(EntityTypeBuilder<BoardMember> builder)
    {
        builder.Property(b => b.Id).ValueGeneratedNever();
        builder.Property(b => b.Name).HasMaxLength(BoardMember.NameMaxLength);
        builder
            .Property(b => b.Role)
            .HasDefaultValue(BoardMemberRole.Member)
            .HasSentinel(BoardMemberRole.Member);
    }
}

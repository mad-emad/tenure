using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Compensation.Domain;

internal sealed class PayStructureComponentConfiguration
    : IEntityTypeConfiguration<PayStructureComponent>
{
    public void Configure(EntityTypeBuilder<PayStructureComponent> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Percentage).HasPrecision(5, 2);
        builder
            .HasOne<PayStructure>()
            .WithMany()
            .HasForeignKey(c => c.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<SalaryComponent>().WithMany().HasForeignKey(c => c.SalaryComponentId);
        builder.ToTable(t =>
            t.HasCheckConstraint(
                "ck_pay_structure_components_calculation",
                "(calculation = 'Flat' AND amount > 0 AND percentage IS NULL) OR (calculation = 'Percentage' AND percentage > 0 AND percentage <= 100 AND amount IS NULL)"
            )
        );
        builder.HasIndex(c => new { c.EmployeeId, c.SalaryComponentId }).IsUnique();
    }
}

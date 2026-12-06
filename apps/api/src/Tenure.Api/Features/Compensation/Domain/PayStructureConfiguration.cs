using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Compensation.Domain;

internal sealed class PayStructureConfiguration : IEntityTypeConfiguration<PayStructure>
{
    public void Configure(EntityTypeBuilder<PayStructure> builder)
    {
        builder.HasKey(p => p.EmployeeId);
        builder.Property(p => p.EmployeeId).ValueGeneratedNever();
        builder.Property(p => p.BasicSalary).HasDefaultValue(0m);
        builder
            .Property(p => p.PaymentMethod)
            .HasDefaultValue(PaymentMethod.BankTransfer)
            .HasSentinel(PaymentMethod.BankTransfer);
        builder
            .HasOne<Employee>()
            .WithOne()
            .HasForeignKey<PayStructure>(p => p.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.ToTable(t =>
            t.HasCheckConstraint("ck_pay_structures_basic_salary", "basic_salary >= 0")
        );
    }
}

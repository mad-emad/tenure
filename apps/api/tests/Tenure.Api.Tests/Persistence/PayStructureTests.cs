using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Persistence;

/// <summary>Every person has one pay structure from the day they are added (03-data-model.md DM-70).</summary>
[Trait("Kind", "Integration")]
public sealed class PayStructureTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DM-70")]
    public async Task The_first_admin_starts_with_a_zero_salary_paid_by_bank_transfer()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);

        var structure = await organization.ReadAsync(db =>
            db.Set<PayStructure>().SingleAsync(p => p.EmployeeId == organization.Admin.Id, Ct)
        );

        Assert.Equal(0m, structure.BasicSalary);
        Assert.Equal(PaymentMethod.BankTransfer, structure.PaymentMethod);
    }

    [Fact]
    [Trait("Req", "DM-70")]
    public async Task A_person_added_by_the_test_builder_has_the_default_pay_structure()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);

        var structure = await organization.ReadAsync(db =>
            db.Set<PayStructure>().SingleAsync(p => p.EmployeeId == person.Id, Ct)
        );

        Assert.Equal(0m, structure.BasicSalary);
        Assert.Equal(PaymentMethod.BankTransfer, structure.PaymentMethod);
    }
}

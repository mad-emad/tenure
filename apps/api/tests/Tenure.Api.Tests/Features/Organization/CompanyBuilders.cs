using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// The Organization module's builders for companies, the reporting line and amounts
/// (07-testing.md TEST-14; ORG-04, ORG-10 to ORG-13, ORG-36).
/// </summary>
public static class CompanyBuilders
{
    public static async Task<Guid> AddCompanyAsync(
        this TestOrganization organization,
        string name,
        CancellationToken ct,
        Guid? parentId = null,
        string legalName = "",
        string registrationNumber = ""
    )
    {
        var company = Company.Create(
            new CompanyDetails(
                name,
                legalName,
                registrationNumber,
                parentId,
                null,
                "",
                "",
                "",
                "",
                "",
                "",
                "",
                ""
            )
        );
        await organization.WriteAsync((_, db) => Task.FromResult(db.Add(company)), ct);
        return company.Id;
    }

    /// <summary>Moves the person to the company.</summary>
    public static Task PlaceInCompanyAsync(
        this TestOrganization organization,
        TestPerson person,
        Guid companyId,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            async (_, db) =>
            {
                var employee = await db.Set<Employee>().SingleAsync(e => e.Id == person.Id, ct);
                // People owns the method that moves a person between companies; until it exists,
                // the builder sets the mapped property through the change tracker.
                db.Entry(employee).Property(e => e.CompanyId).CurrentValue = companyId;
            },
            ct
        );

    /// <summary>Gives the person a basic salary, so the organization holds an amount (ORG-04).</summary>
    public static Task SetBasicSalaryAsync(
        this TestOrganization organization,
        TestPerson person,
        decimal amount,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            async (_, db) =>
            {
                var pay = await db.Set<PayStructure>()
                    .SingleAsync(p => p.EmployeeId == person.Id, ct);
                // Compensation owns the method that sets pay; the builder writes the column.
                db.Entry(pay).Property(p => p.BasicSalary).CurrentValue = amount;
            },
            ct
        );

    /// <summary>Makes the person report to <paramref name="manager"/>, or to nobody.</summary>
    public static Task ReportToAsync(
        this TestOrganization organization,
        TestPerson person,
        TestPerson? manager,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            async (_, db) =>
            {
                var employee = await db.Set<Employee>().SingleAsync(e => e.Id == person.Id, ct);
                employee.ReportTo(
                    manager is null
                        ? null
                        : await db.Set<Employee>().SingleAsync(e => e.Id == manager.Id, ct)
                );
            },
            ct
        );

    public static Task AddCompanyCommentAsync(
        this TestOrganization organization,
        Guid companyId,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            (_, db) =>
                Task.FromResult(
                    db.Add(Comment.OnCompany(companyId, organization.Admin.Id, "A note."))
                ),
            ct
        );
}

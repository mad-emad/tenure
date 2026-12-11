using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// The person lifecycle other modules use (05-architecture.md §3.4): "Hire" (PPL-31) and an
/// approved exit (EXIT-22, EXIT-23, DM-151). The caller saves, so each test saves itself.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class EmployeeDirectoryTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-31")]
    public async Task Hire_creates_the_person_with_a_number_a_first_shift_and_the_offered_pay()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        var id = Guid.Empty;

        await org.WriteAsync(
            async (services, _) =>
                id = (
                    await services
                        .GetRequiredService<IEmployeeDirectory>()
                        .CreateEmployeeAsync(
                            new NewEmployee(
                                new PersonFields
                                {
                                    Name = "Hana Hired",
                                    WorkEmail = $"hana.{Guid.NewGuid():N}@example.test",
                                    CompanyId = org.CompanyId,
                                    JobTitle = "Designer",
                                    JoiningDate = org.Today.AddDays(7),
                                    ReportingManagerId = org.Admin.Id,
                                },
                                shiftId,
                                4200m
                            ),
                            Ct
                        )
                ).Id,
            Ct
        );

        var employee = await org.EmployeeAsync(id);
        Assert.Equal(
            ("Hana Hired", "Designer", org.Admin.Id),
            (employee.Name, employee.JobTitle, employee.ReportingManagerId)
        );
        Assert.Equal(
            (4200m, org.Today.AddDays(7)),
            await org.ReadAsync(async db =>
                (
                    (
                        await db.Set<PayStructure>().SingleAsync(p => p.EmployeeId == id, Ct)
                    ).BasicSalary,
                    (
                        await db.Set<ShiftAssignment>().SingleAsync(a => a.EmployeeId == id, Ct)
                    ).StartsOn
                )
            )
        );
        Assert.Equal(["employee.created"], await org.ActionsAsync(id));
    }

    [Fact]
    [Trait("Req", "DM-151")]
    public async Task An_exit_of_the_last_admin_who_can_act_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);

        var error = await Assert.ThrowsAsync<DomainException>(() =>
            org.WriteAsync(
                (services, _) =>
                    services
                        .GetRequiredService<IEmployeeDirectory>()
                        .EnsureMayLeaveAsync(org.Admin.Id, Ct),
                Ct
            )
        );

        Assert.Equal("people.last_admin", error.Error.Code);
    }

    [Fact]
    [Trait("Req", "EXIT-23")]
    public async Task An_approved_exit_records_the_end_and_drops_later_shift_changes()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        var sam = await org.AddPersonAsync(Ct, joiningDate: org.Today.AddDays(-30));
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(
                    new ShiftAssignment(sam.Id, shiftId, org.Today.AddDays(-30), ""),
                    new ShiftAssignment(sam.Id, shiftId, org.Today.AddDays(20), "")
                );
                return Task.CompletedTask;
            },
            Ct
        );

        await org.WriteAsync(
            (services, _) =>
                services
                    .GetRequiredService<IEmployeeDirectory>()
                    .EndEmploymentAsync(
                        sam.Id,
                        org.Today.AddDays(10),
                        EmploymentEndReason.Resigned,
                        Ct
                    ),
            Ct
        );

        Assert.Equal(org.Today.AddDays(10), (await org.EmployeeAsync(sam.Id)).EndDate);
        Assert.Equal(
            [org.Today.AddDays(-30)],
            await org.ReadAsync(db =>
                db.Set<ShiftAssignment>()
                    .Where(a => a.EmployeeId == sam.Id)
                    .Select(a => a.StartsOn)
                    .ToListAsync(Ct)
            )
        );
        Assert.Equal(["employee.employment-ended"], await org.ActionsAsync(sam.Id));
    }
}

using System.Net;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Activity;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Tests.Features.Attendance;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Activity;

[Trait("Kind", "Integration")]
public sealed class ActivityEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ACT-07")]
    public async Task Only_admins_can_read_activity_and_filters_work()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Sam Staff");
        var entityId = Guid.CreateVersion7();
        var now = org.Api.Clock.GetUtcNow();

        await SeedSampleEventsAsync(org, staff, entityId, now);

        using var staffClient = await AuthedClient.ForAsync(staff, Ct);
        using var forbidden = await staffClient.GetAsync("/api/v1/activity", Ct);
        await Problems.AssertAsync(forbidden, HttpStatusCode.Forbidden, "common.forbidden");

        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);
        var all = await adminClient.GetFromJsonAsync<PagedResponse<ListActivity.Item>>(
            $"/api/v1/activity?entityType=Department&entityId={entityId}&actor={org.Admin.Id}&q=Platform",
            Ct
        );
        Assert.Equal(50, all!.PageSize);
        var match = Assert.Single(all.Items);
        Assert.Equal("Platform Engineering", match.EntityLabel);
        Assert.Equal("name", Assert.Single(match.Changes).Field);

        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var badRange = await adminClient.GetAsync(
            $"/api/v1/activity?from={today:yyyy-MM-dd}&to={today.AddDays(-1):yyyy-MM-dd}",
            Ct
        );
        await Problems.AssertAsync(badRange, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Fact]
    [Trait("Req", "SEC-84")]
    public async Task Compensation_events_are_hidden_from_admins_without_compensation_permission()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var plainAdmin = await org.AddPersonAsync(
            Ct,
            "Pat Admin",
            admin: true,
            compensation: false
        );
        await SeedCompensationEventsAsync(org, plainAdmin, org.Api.Clock.GetUtcNow());

        using var plainClient = await AuthedClient.ForAsync(plainAdmin, Ct);
        var plainList = await plainClient.GetFromJsonAsync<PagedResponse<ListActivity.Item>>(
            "/api/v1/activity",
            Ct
        );
        Assert.DoesNotContain(plainList!.Items, e =>
            string.Equals(e.Action, "compensation.updated", StringComparison.Ordinal)
        );
        Assert.DoesNotContain(plainList.Items, e =>
            string.Equals(
                e.Action,
                "employee.compensation-permission-granted",
                StringComparison.Ordinal
            )
        );
        Assert.DoesNotContain(plainList.Items, e =>
            string.Equals(e.EntityType, "SalaryComponent", StringComparison.Ordinal)
        );
        Assert.Contains(plainList.Items, e =>
            string.Equals(e.EntityLabel, "Operations", StringComparison.Ordinal)
        );

        var plainFilters = await plainClient.GetFromJsonAsync<ListActivityFilters.Response>(
            "/api/v1/activity/filters",
            Ct
        );
        Assert.DoesNotContain(
            "compensation.updated",
            plainFilters!.Actions,
            StringComparer.Ordinal
        );
        Assert.DoesNotContain("SalaryComponent", plainFilters.EntityTypes, StringComparer.Ordinal);

        using var compClient = await AuthedClient.ForAsync(org.Admin, Ct);
        var compList = await compClient.GetFromJsonAsync<PagedResponse<ListActivity.Item>>(
            "/api/v1/activity",
            Ct
        );
        Assert.Contains(compList!.Items, e =>
            string.Equals(e.Action, "compensation.updated", StringComparison.Ordinal)
        );
        Assert.Contains(compList.Items, e =>
            string.Equals(e.EntityType, "SalaryComponent", StringComparison.Ordinal)
        );
    }

    [Fact]
    [Trait("Req", "DASH-16")]
    public async Task Sign_in_activity_counts_all_sign_ins_over_seven_local_days()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var now = org.Api.Clock.GetUtcNow();
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(
                    new SignInEvent(org.Admin.Id, now.AddHours(-2)),
                    new SignInEvent(org.Admin.Id, now.AddHours(-1)),
                    new SignInEvent(org.Admin.Id, now.AddDays(-2)),
                    new SignInEvent(org.Admin.Id, now.AddDays(-10))
                );
                return Task.CompletedTask;
            },
            Ct
        );

        // AuthedClient.ForAsync performs one real sign-in, adding +1 today.
        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);
        var summary = await adminClient.GetFromJsonAsync<SignInActivityResponse>(
            "/api/v1/sign-in-activity",
            AttendanceBuilders.Json,
            Ct
        );
        Assert.Equal(7, summary!.Days.Count);
        Assert.Equal(4, summary.Total);
        Assert.Equal(3, summary.Days[^1].Count);
    }

    [Fact]
    [Trait("Req", "DASH-16")]
    public async Task Sign_in_activity_counts_the_people_absent_on_each_past_day()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        // On the standard shift since January with no punches: absent on every past working day.
        await org.AddStaffAsync(Ct, "Avery Absent");
        await org.AddStaffAsync(Ct, "Blake Absent");

        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);
        var summary = await adminClient.GetFromJsonAsync<SignInActivityResponse>(
            "/api/v1/sign-in-activity",
            AttendanceBuilders.Json,
            Ct
        );

        Assert.Contains(summary!.Days, d => d.Absent >= 2);
        // Today is not labelled yet, so no one counts as absent on it.
        Assert.Equal(0, summary.Days[^1].Absent);
    }

    [Fact]
    [Trait("Req", "DASH-16")]
    public async Task Sign_in_activity_marks_the_weekend_days_of_the_window()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddStaffAsync(Ct, "Avery Absent");

        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);
        var summary = await adminClient.GetFromJsonAsync<SignInActivityResponse>(
            "/api/v1/sign-in-activity",
            AttendanceBuilders.Json,
            Ct
        );

        // Seven days always hold the standard shift's two days off, and no absence falls on them.
        var weekend = summary!.Days.Where(d => d.DayOff == DayOff.Weekend).ToList();
        Assert.Equal(2, weekend.Count);
        Assert.All(weekend, d => Assert.Equal(0, d.Absent));
        Assert.Equal(5, summary.Days.Count(d => d.DayOff is null));
    }

    private static Task SeedSampleEventsAsync(
        TestOrganization org,
        TestPerson staff,
        Guid entityId,
        DateTimeOffset now
    ) =>
        org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(
                    new AuditEvent(
                        now.AddHours(-2),
                        org.Admin.Id,
                        org.Admin.Name,
                        "department.created",
                        "Department",
                        entityId,
                        "Platform Engineering",
                        """[{"field":"name","from":null,"to":"Platform Engineering"}]""",
                        ""
                    ),
                    new AuditEvent(
                        now.AddDays(-5),
                        staff.Id,
                        staff.Name,
                        "expense-request.created",
                        "ExpenseRequest",
                        Guid.CreateVersion7(),
                        "Old receipt",
                        null,
                        ""
                    )
                );
                return Task.CompletedTask;
            },
            Ct
        );

    private static Task SeedCompensationEventsAsync(
        TestOrganization org,
        TestPerson plainAdmin,
        DateTimeOffset now
    ) =>
        org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(
                    new AuditEvent(
                        now.AddMinutes(-10),
                        org.Admin.Id,
                        org.Admin.Name,
                        "compensation.updated",
                        "Employee",
                        plainAdmin.Id,
                        plainAdmin.Name,
                        """[{"field":"basicSalary"}]""",
                        ""
                    ),
                    new AuditEvent(
                        now.AddMinutes(-9),
                        org.Admin.Id,
                        org.Admin.Name,
                        "employee.compensation-permission-granted",
                        "Employee",
                        plainAdmin.Id,
                        plainAdmin.Name,
                        null,
                        ""
                    ),
                    new AuditEvent(
                        now.AddMinutes(-8),
                        org.Admin.Id,
                        org.Admin.Name,
                        "salary-component.created",
                        "SalaryComponent",
                        Guid.CreateVersion7(),
                        "Housing allowance",
                        null,
                        ""
                    ),
                    new AuditEvent(
                        now.AddMinutes(-5),
                        org.Admin.Id,
                        org.Admin.Name,
                        "department.created",
                        "Department",
                        Guid.CreateVersion7(),
                        "Operations",
                        null,
                        ""
                    )
                );
                return Task.CompletedTask;
            },
            Ct
        );
}

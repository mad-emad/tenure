using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;
using OrganizationEntity = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// The People module's test builders (07-testing.md TEST-14). A Minimal organization has no
/// shift, and every new person needs one (PPL-30), so a test that creates people adds one first.
/// </summary>
public static class EmployeeBuilders
{
    public const string Employees = "/api/v1/employees";

    /// <summary>The API's wire format: camel case names and camel case enum strings.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Reads a response body in the API's wire format.</summary>
    public static async Task<T> BodyAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json, TestContext.Current.CancellationToken))!;

    public static async Task<Guid> AddShiftAsync(
        this TestOrganization organization,
        CancellationToken ct,
        string name = "Day shift"
    )
    {
        var shift = new Shift(
            name,
            new TimeOnly(9, 0),
            new TimeOnly(17, 0),
            480,
            240,
            Shift.DefaultWorkingDays
        );
        await organization.WriteAsync((_, db) => Task.FromResult(db.Add(shift)), ct);
        return shift.Id;
    }

    /// <summary>The body of a valid new person, which a test changes with <c>with</c>.</summary>
    public static NewPerson NewPerson(this TestOrganization organization, Guid shiftId) =>
        new(
            "Nia Newcomer",
            $"nia.{Guid.NewGuid():N}@example.test",
            organization.CompanyId,
            shiftId,
            organization.Today
        );

    /// <summary>A check-in day of the person, which pins their joining and end dates (PPL-06, PPL-80).</summary>
    public static Task AddAttendanceDayAsync(
        this TestOrganization organization,
        TestPerson person,
        DateOnly date,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            (_, db) => Task.FromResult(db.Add(new AttendanceDay(person.Id, date))),
            ct
        );

    /// <summary>
    /// Turns the organization into a demo whose three protected people are the ones given
    /// (09-demo.md DEMO-22). The Demo module owns the factory method; a test of an existing
    /// organization sets the mapped properties through the change tracker.
    /// </summary>
    public static Task MakeDemoAsync(
        this TestOrganization organization,
        Guid adminId,
        Guid teamLeadId,
        Guid contributorId,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            async (_, db) =>
            {
                var entry = db.Entry(
                    await db.Set<OrganizationEntity>().SingleAsync(o => o.Id == organization.Id, ct)
                );
                entry.Property(o => o.IsDemo).CurrentValue = true;
                entry.Property(o => o.DemoExpiresAt).CurrentValue = organization
                    .Api.Clock.GetUtcNow()
                    .AddHours(4);
                entry.Property(o => o.DemoAdminId).CurrentValue = adminId;
                entry.Property(o => o.DemoTeamLeadId).CurrentValue = teamLeadId;
                entry.Property(o => o.DemoContributorId).CurrentValue = contributorId;
            },
            ct
        );

    public static Task<Employee> EmployeeAsync(this TestOrganization organization, Guid id) =>
        organization.ReadAsync(db =>
            db.Set<Employee>()
                .AsNoTracking()
                .SingleAsync(e => e.Id == id, TestContext.Current.CancellationToken)
        );

    public static Task<Account> AccountAsync(this TestOrganization organization, Guid id) =>
        organization.ReadAsync(db =>
            db.Set<Account>()
                .AsNoTracking()
                .SingleAsync(a => a.Id == id, TestContext.Current.CancellationToken)
        );

    /// <summary>The audit actions recorded on an entity, oldest first.</summary>
    public static Task<IReadOnlyList<string>> ActionsAsync(
        this TestOrganization organization,
        Guid entityId
    ) =>
        organization.ReadAsync<IReadOnlyList<string>>(async db =>
            await db.Set<AuditEvent>()
                .Where(e => e.EntityId == entityId)
                .OrderBy(e => e.OccurredAt)
                .ThenBy(e => e.Id)
                .Select(e => e.Action)
                .ToListAsync(TestContext.Current.CancellationToken)
        );
}

/// <summary>A create-person body with the required fields; JSON names are camel case.</summary>
public sealed record NewPerson(
    string Name,
    string WorkEmail,
    Guid CompanyId,
    Guid ShiftId,
    DateOnly JoiningDate
)
{
    public Guid? ReportingManagerId { get; init; }
    public Guid? DepartmentId { get; init; }
    public string JobTitle { get; init; } = "";
    public string PersonalEmail { get; init; } = "";
    public DateOnly? DateOfBirth { get; init; }
    public bool SendInvitation { get; init; } = true;
}

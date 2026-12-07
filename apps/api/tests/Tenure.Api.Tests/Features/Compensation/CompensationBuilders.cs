using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>Compensation test data builders on <see cref="TestOrganization"/>.</summary>
internal static class CompensationBuilders
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static async Task<Guid> AddSalaryComponentAsync(
        this TestOrganization org,
        string name,
        SalaryComponentKind kind = SalaryComponentKind.Earning,
        bool isActive = true,
        string description = "",
        CancellationToken ct = default
    )
    {
        var component = new SalaryComponent(name, description, kind);
        if (!isActive)
        {
            component.Change(name, description, kind, false);
        }

        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(component);
                return Task.CompletedTask;
            },
            ct
        );
        return component.Id;
    }

    public static async Task<Guid> AssignFlatComponentAsync(
        this TestOrganization org,
        TestPerson person,
        Guid componentId,
        decimal amount,
        CancellationToken ct = default
    )
    {
        var assignment = PayStructureComponent.Flat(person.Id, componentId, amount);
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(assignment);
                return Task.CompletedTask;
            },
            ct
        );
        return assignment.Id;
    }

    public static async Task<Guid> AddLoanTypeAsync(
        this TestOrganization org,
        string name = "Salary advance",
        bool isActive = true,
        string description = "",
        CancellationToken ct = default
    )
    {
        var type = new LoanType(name, description);
        if (!isActive)
        {
            type.Change(name, description, false);
        }

        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(type);
                return Task.CompletedTask;
            },
            ct
        );
        return type.Id;
    }

    public static Task EndEmploymentAsync(
        this TestOrganization org,
        TestPerson person,
        DateOnly endDate,
        CancellationToken ct = default
    ) =>
        org.WriteAsync(
            async (_, db) =>
            {
                var employee = await db.Set<Employee>().SingleAsync(e => e.Id == person.Id, ct);
                employee.EndEmployment(endDate, EmploymentEndReason.Resigned);
            },
            ct
        );
}

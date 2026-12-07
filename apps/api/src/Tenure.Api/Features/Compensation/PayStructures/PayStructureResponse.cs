using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// One person's pay structure: basic salary, payment method and component assignments with each
/// line's amount (COMP-10, COMP-11), and whether the caller may change it (COMP-12, X-48). Returned
/// only to the person or a holder of the compensation permission (COMP-20, COMP-21).
/// </summary>
public sealed record PayStructureResponse(
    PayStructureResponse.Person Employee,
    decimal BasicSalary,
    PaymentMethod PaymentMethod,
    IReadOnlyList<PayStructureResponse.Assignment> Components,
    PayStructureResponse.Actions Can
)
{
    public sealed record Person(Guid Id, string Name, string EmployeeNumber, DateOnly? EndDate);

    /// <summary>One component assignment; <see cref="LineAmount"/> is its amount in the preview.</summary>
    public sealed record Assignment(
        Guid Id,
        Guid SalaryComponentId,
        string Name,
        SalaryComponentKind Kind,
        bool IsActive,
        ComponentCalculation Calculation,
        decimal? Amount,
        decimal? Percentage,
        decimal LineAmount
    );

    /// <summary><see cref="Edit"/>: a holder, not on their own record, while employment lasts.</summary>
    public sealed record Actions(bool Edit);

    public static async Task<PayStructureResponse> LoadAsync(
        AppDbContext db,
        Access access,
        OrgClock clock,
        Guid employeeId,
        CancellationToken ct
    )
    {
        var person = await PayPerson.RequireAsync(db, employeeId, ct);
        var structure = await db.Set<PayStructure>()
            .AsNoTracking()
            .SingleAsync(p => p.EmployeeId == employeeId, ct);
        var assignments = (await PayData.AssignmentsAsync(db, [employeeId], ct))
            .OrderBy(a => a.Kind)
            .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.Name, StringComparer.Ordinal)
            .ThenBy(a => a.Id)
            .ToList();
        return new PayStructureResponse(
            new Person(person.Id, person.Name, person.EmployeeNumber, person.EndDate),
            structure.BasicSalary,
            structure.PaymentMethod,
            [
                .. assignments.Select(a => new Assignment(
                    a.Id,
                    a.SalaryComponentId,
                    a.Name,
                    a.Kind,
                    a.IsActive,
                    a.Calculation,
                    a.Amount,
                    a.Percentage,
                    CompensationRules.LineAmount(
                        structure.BasicSalary,
                        a.Calculation,
                        a.Amount,
                        a.Percentage
                    )
                )),
            ],
            new Actions(
                !access.IsSelf(employeeId)
                    && access.CanViewPayOf(employeeId)
                    && !person.HasEnded(clock.Today)
            )
        );
    }
}

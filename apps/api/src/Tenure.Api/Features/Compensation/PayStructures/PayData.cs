using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// Reads the component assignments of one or many pay structures with their component's name and
/// kind, the input of the one preview calculation (COMP-31).
/// </summary>
internal static class PayData
{
    public sealed record Assignment(
        Guid Id,
        Guid EmployeeId,
        Guid SalaryComponentId,
        string Name,
        SalaryComponentKind Kind,
        bool IsActive,
        ComponentCalculation Calculation,
        decimal? Amount,
        decimal? Percentage
    )
    {
        public PayInput Input => new(Name, Kind, Calculation, Amount, Percentage);
    }

    /// <summary>The assignments of the people <paramref name="employeeIds"/> lists.</summary>
    public static Task<List<Assignment>> AssignmentsAsync(
        AppDbContext db,
        IReadOnlyCollection<Guid> employeeIds,
        CancellationToken ct
    ) =>
        (
            from a in db.Set<PayStructureComponent>()
            join c in db.Set<SalaryComponent>() on a.SalaryComponentId equals c.Id
            where employeeIds.Contains(a.EmployeeId)
            orderby c.Kind, c.Name, c.Id
            select new Assignment(
                a.Id,
                a.EmployeeId,
                a.SalaryComponentId,
                c.Name,
                c.Kind,
                c.IsActive,
                a.Calculation,
                a.Amount,
                a.Percentage
            )
        )
            .AsNoTracking()
            .ToListAsync(ct);
}

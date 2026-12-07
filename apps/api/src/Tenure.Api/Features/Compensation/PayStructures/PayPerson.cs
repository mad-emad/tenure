using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// The person a pay structure or preview belongs to, with the employment facts the preview shows
/// and needs (COMP-30, COMP-34, COMP-35).
/// </summary>
public sealed record PayPerson(
    Guid Id,
    string Name,
    string EmployeeNumber,
    string JobTitle,
    string CompanyName,
    string? DepartmentName,
    DateOnly JoiningDate,
    DateOnly? EndDate
)
{
    /// <summary>The person, or 404 when the id is not a person of this organization.</summary>
    public static async Task<PayPerson> RequireAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    ) =>
        await (
            from e in db.Set<Employee>()
            join c in db.Set<Company>() on e.CompanyId equals c.Id
            where e.Id == employeeId
            select new PayPerson(
                e.Id,
                e.Name,
                e.EmployeeNumber,
                e.JobTitle,
                c.Name,
                db.Set<Department>()
                    .Where(d => d.Id == e.DepartmentId)
                    .Select(d => d.Name)
                    .FirstOrDefault(),
                e.JoiningDate,
                e.EndDate
            )
        )
            .AsNoTracking()
            .SingleOrDefaultAsync(ct)
        ?? throw new Common.Errors.DomainException(Common.Errors.CommonErrors.NotFound);

    /// <summary>Employment ended before today: the last working day has passed.</summary>
    public bool HasEnded(DateOnly today) => EndDate is { } end && end < today;
}

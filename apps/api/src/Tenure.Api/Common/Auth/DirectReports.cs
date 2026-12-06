using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Common.Auth;

/// <summary>The direct reports of a person on a date: not Ended, naming them as manager.</summary>
internal static class DirectReports
{
    public static IQueryable<Employee> Of(AppDbContext db, Guid managerId, DateOnly today) =>
        db.Set<Employee>()
            .Where(e =>
                e.ReportingManagerId == managerId && (e.EndDate == null || e.EndDate >= today)
            );

    public static Task<bool> AnyAsync(
        AppDbContext db,
        Guid managerId,
        DateOnly today,
        CancellationToken ct
    ) => Of(db, managerId, today).AnyAsync(ct);
}

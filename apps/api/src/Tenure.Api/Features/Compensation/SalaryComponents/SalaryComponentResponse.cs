using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.SalaryComponents;

/// <summary>
/// One salary component with the number of people it is assigned to: names, kinds and counts
/// carry no one's pay (COMP-02, COMP-05).
/// </summary>
public sealed record SalaryComponentResponse(
    Guid Id,
    string Name,
    string Description,
    SalaryComponentKind Kind,
    bool IsActive,
    int PeopleCount
)
{
    public static async Task<SalaryComponentResponse> LoadAsync(
        AppDbContext db,
        SalaryComponent c,
        CancellationToken ct
    ) =>
        new(
            c.Id,
            c.Name,
            c.Description,
            c.Kind,
            c.IsActive,
            await db.Set<PayStructureComponent>().CountAsync(p => p.SalaryComponentId == c.Id, ct)
        );
}

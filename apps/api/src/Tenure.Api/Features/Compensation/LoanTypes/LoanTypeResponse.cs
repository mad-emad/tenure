using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.LoanTypes;

/// <summary>One loan type with the number of loans that refer to it (LOAN-01, LOAN-03).</summary>
public sealed record LoanTypeResponse(
    Guid Id,
    string Name,
    string Description,
    bool IsActive,
    int LoanCount
)
{
    public static async Task<LoanTypeResponse> LoadAsync(
        AppDbContext db,
        LoanType t,
        CancellationToken ct
    ) =>
        new(
            t.Id,
            t.Name,
            t.Description,
            t.IsActive,
            await db.Set<Loan>().CountAsync(l => l.LoanTypeId == t.Id, ct)
        );
}

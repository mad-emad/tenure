using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>Loading a loan in the order of 04-security.md AUTHZ-05: the row (404), then the caller (403).</summary>
internal static class LoanChecks
{
    /// <summary>The caller's own loan, for editing or withdrawing it (LOAN-11).</summary>
    public static async Task<Loan> RequireOwnAsync(
        AppDbContext db,
        Access access,
        Guid id,
        CancellationToken ct
    )
    {
        var loan = await db.RequireAsync<Loan>(id, ct);
        if (!access.IsSelf(loan.EmployeeId))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        return loan;
    }

    /// <summary>
    /// A loan an Admin other than the owner may decide or progress (LOAN-12); the owner is refused
    /// with <c>compensation.own_request</c>, except on the sole Admin's payment steps (LOAN-17,
    /// LOAN-18). The state is checked by the entity.
    /// </summary>
    public static async Task<Loan> RequireDecidableAsync(
        AppDbContext db,
        Access access,
        DecisionKind kind,
        Guid id,
        CancellationToken ct
    )
    {
        var loan = await db.RequireAsync<Loan>(id, ct);
        await access.EnsureMayDecideAsync(kind, loan.EmployeeId, ct);
        return loan;
    }
}

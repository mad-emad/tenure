using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// The Paid out and Completed steps (LOAN-17, LOAN-18): an Admin other than the owner, or the sole
/// Admin on their own automatically approved loan, audited with the reason (D64, AUTHZ-14).
/// </summary>
internal static class LoanPayments
{
    /// <summary>Loads the loan, checks the caller, and says whether the caller is the owner with no other Admin.</summary>
    public static async Task<(Loan Loan, bool OwnerAlone)> RequireAsync(
        AppDbContext db,
        Access access,
        Guid id,
        CancellationToken ct
    )
    {
        var loan = await LoanChecks.RequireDecidableAsync(db, access, LoanApproval.Payment, id, ct);
        var ownerAlone =
            access.IsSelf(loan.EmployeeId)
            && (await access.EligibleDecidersAsync(LoanApproval.Payment, loan.EmployeeId, ct)).Count
                == 0;
        return (loan, ownerAlone);
    }

    /// <summary>The step's event, with the note of D64 when the owner recorded it.</summary>
    public static void Record(
        IActivityLog activity,
        ActivityAction action,
        Loan loan,
        bool byOwner
    ) => activity.Record(action, loan, byOwner ? CompensationRules.RecordedByRequesterNote : null);
}

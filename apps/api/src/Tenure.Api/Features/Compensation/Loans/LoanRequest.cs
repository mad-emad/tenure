using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// A loan's terms as asking for one and editing it while it waits take them: an active type, an
/// amount and a reason (LOAN-10, LOAN-11). It names no person: a loan is always the caller's
/// own (04-security.md ISO-03).
/// </summary>
public sealed record LoanRequest
{
    [Required]
    public required Guid? LoanTypeId { get; init; }

    /// <summary>More than 0, two decimals at most (X-12).</summary>
    [Required, Range(typeof(decimal), "0.01", "9999999999.99")]
    public required decimal? Amount { get; init; }

    [Required, StringLength(Loan.ReasonMaxLength)]
    public required string Reason
    {
        get;
        init => field = TextInput.Clean(value);
    }

    /// <summary>
    /// The chosen type, which must exist (422) and be active (400 on <c>loanTypeId</c>, LOAN-02),
    /// after the amount's decimals are checked.
    /// </summary>
    internal async Task<LoanType> ValidateAsync(AppDbContext db, CancellationToken ct)
    {
        if (!CompensationRules.HasAtMostTwoDecimals(Amount!.Value))
        {
            throw new InvalidRequestException("amount", "Use at most two decimals.");
        }

        var type = await db.RequireReferenceAsync<LoanType>(LoanTypeId!.Value, "loanTypeId", ct);
        if (!type.IsActive)
        {
            throw new InvalidRequestException("loanTypeId", "This loan type is switched off.");
        }

        return type;
    }
}

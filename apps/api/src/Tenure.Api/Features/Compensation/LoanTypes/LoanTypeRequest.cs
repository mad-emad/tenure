using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.LoanTypes;

/// <summary>A loan type as creating and editing take it (LOAN-01).</summary>
public sealed record LoanTypeRequest
{
    [Required, StringLength(LoanType.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(LoanType.DescriptionMaxLength)]
    public string? Description
    {
        get;
        init => field = TextInput.Clean(value);
    }

    /// <summary>On when left out (LOAN-01); off keeps it from new loans (LOAN-02).</summary>
    public bool? IsActive { get; init; }
}

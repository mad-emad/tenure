using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.SalaryComponents;

/// <summary>A salary component as creating and editing take it (COMP-01).</summary>
public sealed record SalaryComponentRequest
{
    [Required, StringLength(SalaryComponent.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(SalaryComponent.DescriptionMaxLength)]
    public string? Description
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [Required]
    public required SalaryComponentKind? Kind { get; init; }

    /// <summary>On when left out (COMP-01); off hides it from new assignments (COMP-04).</summary>
    public bool? IsActive { get; init; }
}

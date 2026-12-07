using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary>The fields of a milestone that adding and editing send (ORG-42).</summary>
public sealed record MilestoneRequest
{
    [Range(Milestone.MinYear, Milestone.MaxYear)]
    public required int Year { get; init; }

    [Required, StringLength(Milestone.TitleMaxLength)]
    public required string Title
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [StringLength(Milestone.DescriptionMaxLength)]
    public string? Description
    {
        get;
        init => field = TextInput.Clean(value);
    }

    /// <summary>The year runs from 1800 to next year, which depends on today (ORG-42).</summary>
    public void EnsureYearAllowed(DateOnly today)
    {
        if (Year < Milestone.MinYear || Year > today.Year + 1)
        {
            throw new InvalidRequestException(
                "year",
                $"The year must be from {Milestone.MinYear} to {today.Year + 1}."
            );
        }
    }
}

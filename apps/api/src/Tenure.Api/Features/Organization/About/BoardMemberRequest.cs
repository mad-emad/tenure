using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary>The fields of a board member that adding and editing send (ORG-43).</summary>
public sealed record BoardMemberRequest
{
    [Required, StringLength(BoardMember.NameMaxLength)]
    public required string Name
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [Required]
    public required BoardMemberRole Role { get; init; }
}

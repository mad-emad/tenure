using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Features.Organization;

/// <summary>
/// The form of every image endpoint of the module: one uploaded file, or in a demo organization
/// the key of a built-in sample (X-61, X-64, 04-security.md SEC-53).
/// </summary>
public sealed record ImageUpload
{
    public IFormFile? File { get; init; }

    [StringLength(200)]
    public string? SampleKey
    {
        get;
        init => field = TextInput.Clean(value);
    }
}

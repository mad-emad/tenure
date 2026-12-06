using System.ComponentModel.DataAnnotations;

namespace Tenure.Api.Common.Configuration;

/// <summary><c>Tenure:PublicUrl</c>: the address people type (08-self-hosting.md §3.2, SEC-62).</summary>
public sealed class TenureOptions : IValidatableObject
{
    public const string Section = "Tenure";

    /// <summary>The default of the variables table, which Compose also supplies.</summary>
    public string PublicUrl { get; set; } = "http://localhost:3000";

    public Uri PublicUri => new(PublicUrl.TrimEnd('/'), UriKind.Absolute);

    /// <summary>The cookie's Secure flag and prefix follow the scheme of the public URL (SEC-08, CFG-08).</summary>
    public bool IsHttps =>
        string.Equals(PublicUri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal);

    /// <summary>The origin of the public URL, for the same-origin check (SEC-27).</summary>
    public string Origin => PublicUri.GetLeftPart(UriPartial.Authority);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (
            !Uri.TryCreate(PublicUrl, UriKind.Absolute, out var uri)
            || (
                !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)
            )
            || uri.AbsolutePath.Trim('/').Length > 0
        )
        {
            yield return new ValidationResult(
                "Tenure:PublicUrl must be an absolute http or https URL without a path",
                [nameof(PublicUrl)]
            );
        }
    }
}

using System.ComponentModel.DataAnnotations;

namespace Tenure.Api.Common.Configuration;

/// <summary>
/// <c>ConnectionStrings:Tenure</c>, the one required secret, validated at start like every other
/// option, so a missing value stops the process with a line that names the key and never the
/// value (04-security.md SEC-70, 08-self-hosting.md CFG-01). It is read through
/// <see cref="ConnectionStrings.Tenure"/>.
/// </summary>
public sealed class DatabaseOptions
{
    public const string Section = "ConnectionStrings";

    [Required(ErrorMessage = "ConnectionStrings:Tenure is required")]
    public string? Tenure { get; set; }
}

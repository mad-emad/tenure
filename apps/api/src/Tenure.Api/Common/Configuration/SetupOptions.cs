using System.ComponentModel.DataAnnotations;

namespace Tenure.Api.Common.Configuration;

/// <summary><c>Tenure:Setup</c>: the optional configured setup code (04-security.md SEC-32, HOST-52).</summary>
public sealed class SetupOptions
{
    public const string Section = "Tenure:Setup";

    [MinLength(16, ErrorMessage = "Tenure:Setup:Code must be at least 16 characters")]
    public string? Code { get; set; }
}

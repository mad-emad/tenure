using System.ComponentModel.DataAnnotations;

namespace Tenure.Api.Common.Configuration;

/// <summary><c>Tenure:Storage</c>: the folder of uploaded files (08-self-hosting.md HOST-60).</summary>
public sealed class StorageOptions
{
    public const string Section = "Tenure:Storage";

    [Required(ErrorMessage = "Tenure:Storage:Path is required")]
    public string Path { get; set; } = "";
}

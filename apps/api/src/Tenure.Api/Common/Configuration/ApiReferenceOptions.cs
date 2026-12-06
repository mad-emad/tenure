namespace Tenure.Api.Common.Configuration;

/// <summary><c>Tenure:ApiReference</c>: serve the OpenAPI document and the reference (API-70).</summary>
public sealed class ApiReferenceOptions
{
    public const string Section = "Tenure:ApiReference";

    public bool Enabled { get; set; }
}

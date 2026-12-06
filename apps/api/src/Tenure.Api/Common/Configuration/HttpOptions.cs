namespace Tenure.Api.Common.Configuration;

/// <summary><c>Tenure:Http</c>: the client-address header set by a proxy (SEC-61, HOST-96).</summary>
public sealed class HttpOptions
{
    public const string Section = "Tenure:Http";

    public string? ClientIpHeader { get; set; }
}

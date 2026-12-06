namespace Tenure.Api.Common.Auth;

/// <summary>
/// How session validation treats a cookie on an endpoint (04-security.md SEC-10). Set with
/// <see cref="SessionEndpointExtensions"/>.
/// </summary>
public enum SessionHandling
{
    /// <summary>The anonymous identity endpoints: the cookie is not validated and is left as it is.</summary>
    Ignore,

    /// <summary>Instance, demo and sign-out endpoints: an ended demo cookie is treated as absent and cleared.</summary>
    ToleratesEndedDemo,
}

/// <summary>Endpoint metadata carrying a <see cref="SessionHandling"/>.</summary>
public sealed record SessionMetadata(SessionHandling Handling);

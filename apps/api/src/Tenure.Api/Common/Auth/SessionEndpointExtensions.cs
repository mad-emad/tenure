namespace Tenure.Api.Common.Auth;

public static class SessionEndpointExtensions
{
    /// <summary>
    /// For the anonymous identity endpoints of SEC-10: a session cookie is not validated, the
    /// request is handled as anonymous, and the cookie is left as it is.
    /// </summary>
    public static TBuilder IgnoreSession<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new SessionMetadata(SessionHandling.Ignore));

    /// <summary>
    /// For <c>GET /instance</c>, the demo endpoints and sign-out (SEC-10): an expired demo cookie
    /// is treated as absent and cleared, which is not an error.
    /// </summary>
    public static TBuilder ToleratesEndedDemo<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new SessionMetadata(SessionHandling.ToleratesEndedDemo));
}

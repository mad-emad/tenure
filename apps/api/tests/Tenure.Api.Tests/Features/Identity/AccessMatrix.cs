using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Identity;

/// <summary>The Identity module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class IdentityAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            new("GET", "/api/v1/session", AccessWords.Self),
            new("POST", "/api/v1/session", AccessWords.Anonymous),
            new("DELETE", "/api/v1/session", AccessWords.Anonymous),
            new("POST", "/api/v1/password-resets", AccessWords.Anonymous),
            new("POST", "/api/v1/password-resets/complete", AccessWords.Anonymous),
            new("POST", "/api/v1/invitations/preview", AccessWords.Anonymous),
            new("POST", "/api/v1/invitations/accept", AccessWords.Anonymous),
            new("PUT", "/api/v1/me/password", AccessWords.Self),
        ];
}

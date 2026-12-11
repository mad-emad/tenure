using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Praise;

/// <summary>The Praise module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class PraiseAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            new("GET", "/api/v1/praise", AccessWords.Any),
            new("GET", "/api/v1/praise/{id:guid}", AccessWords.Any),
            new("POST", "/api/v1/praise", AccessWords.Any),
            new("DELETE", "/api/v1/praise/{id:guid}", AccessWords.Self | AccessWords.Admin),
        ];
}

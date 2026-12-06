using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Setup;

/// <summary>The Setup module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class SetupAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            new("GET", "/api/v1/instance", AccessWords.Anonymous),
            new("POST", "/api/v1/setup", AccessWords.Anonymous),
            new("POST", "/api/v1/setup/code-check", AccessWords.Anonymous),
        ];
}

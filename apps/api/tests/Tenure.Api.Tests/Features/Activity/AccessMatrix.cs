using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Activity;

/// <summary>The Activity module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class ActivityAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            new("GET", "/api/v1/activity", AccessWords.Admin),
            new("GET", "/api/v1/activity/filters", AccessWords.Admin),
            new("GET", "/api/v1/sign-in-activity", AccessWords.Admin),
        ];
}

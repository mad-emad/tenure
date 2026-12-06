using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.People;

/// <summary>The People module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class PeopleAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

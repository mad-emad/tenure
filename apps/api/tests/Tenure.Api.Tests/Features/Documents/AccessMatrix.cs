using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Documents;

/// <summary>The Documents module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class DocumentsAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

/// <summary>The Expenses module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class ExpensesAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [];
}

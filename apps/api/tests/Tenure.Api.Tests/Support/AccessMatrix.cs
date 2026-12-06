namespace Tenure.Api.Tests.Support;

/// <summary>
/// The access words of the permission table (04-security.md §4). A row lists the words that
/// allow its endpoint; <see cref="Anonymous"/> marks an endpoint that needs no session.
/// </summary>
[Flags]
public enum AccessWords
{
    None = 0,
    Anonymous = 1,
    Any = 2,
    Self = 4,
    Manager = 8,
    Admin = 16,
    Compensation = 32,
}

/// <summary>
/// One endpoint's entry of the permission matrix (AUTHZ-20, TEST-27). <see cref="Path"/> builds
/// the URL for the person whose record is concerned; without it, every route parameter is filled
/// with a fresh id, so the endpoint concerns no person and a Self row is the caller's own.
/// </summary>
public sealed record AccessRow(
    string Method,
    string Route,
    AccessWords Allowed,
    Func<Guid, string>? Path = null
)
{
    public override string ToString() => $"{Method} {Route}";
}

/// <summary>
/// A module's rows of the permission matrix, in <c>tests/Features/&lt;Module&gt;/AccessMatrix.cs</c>.
/// <c>PermissionMatrixTests</c> discovers every implementation.
/// </summary>
public interface IAccessMatrix
{
    public IEnumerable<AccessRow> Rows { get; }
}

/// <summary>Finds every module's matrix in the test assembly.</summary>
public static class AccessMatrices
{
    public static IReadOnlyList<AccessRow> All { get; } =
    [
        .. typeof(AccessMatrices)
            .Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .Where(type => typeof(IAccessMatrix).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .SelectMany(type => ((IAccessMatrix)Activator.CreateInstance(type)!).Rows),
    ];
}

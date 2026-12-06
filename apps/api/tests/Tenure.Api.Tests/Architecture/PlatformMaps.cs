using Tenure.Api.Common.Files;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The platform's own endpoint, the file download, in the permission matrix. Its answer depends on
/// the record the file belongs to (SEC-52), which <see cref="FileDownloadTests"/> covers; here a
/// signed-in caller is never refused by the policy.
/// </summary>
public sealed class PlatformAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows => [new("GET", "/api/v1/files/{id:guid}", AccessWords.Any)];
}

/// <summary>The platform's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class PlatformSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/files"] = typeof(StoredFile),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal);
}

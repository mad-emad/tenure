using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Identity;

/// <summary>
/// The Identity module's part of the sweep type map (04-security.md ISO-18 step 8). Its routes
/// carry link tokens, never record ids, so it has no entries.
/// </summary>
public sealed class IdentitySweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal);
}

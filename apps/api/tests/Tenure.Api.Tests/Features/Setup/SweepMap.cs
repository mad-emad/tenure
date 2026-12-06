using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Setup;

/// <summary>
/// The Setup module's part of the sweep type map (04-security.md ISO-18 step 8). Setup takes no
/// record id, so it has no entries.
/// </summary>
public sealed class SetupSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal);
}

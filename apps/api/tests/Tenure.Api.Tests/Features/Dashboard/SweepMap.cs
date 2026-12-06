using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Dashboard;

/// <summary>The Dashboard module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class DashboardSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal);
}

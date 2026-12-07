using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>The Organization module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class OrganizationSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/departments"] = typeof(Department),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal);
}

using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Praise;

/// <summary>The Praise module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class PraiseSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/praise"] = typeof(Api.Features.Praise.Domain.Praise),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal) { ["recipientId"] = typeof(Employee) };
}

using Tenure.Api.Common.Files;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Exits;

/// <summary>The Exits module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class ExitsSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/exits"] = typeof(ExitRequest),
            ["/api/v1/exits/{id}/attachments"] = typeof(StoredFile),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal);
}

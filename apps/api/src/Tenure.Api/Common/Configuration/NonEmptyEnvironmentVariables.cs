using Microsoft.Extensions.Configuration.EnvironmentVariables;

namespace Tenure.Api.Common.Configuration;

/// <summary>
/// Environment variables loaded as the default source does, minus every entry whose value is
/// empty or whitespace, so an empty Compose variable leaves the option's default
/// (08-self-hosting.md CFG-03, 05-architecture.md API-46).
/// </summary>
public sealed class NonEmptyEnvironmentVariables(string? prefix)
    : EnvironmentVariablesConfigurationProvider(prefix)
{
    public override void Load()
    {
        base.Load();
        foreach (
            var key in Data.Where(entry => string.IsNullOrWhiteSpace(entry.Value))
                .Select(e => e.Key)
                .ToList()
        )
        {
            Data.Remove(key);
        }
    }

    /// <summary>Replaces each default environment-variables source of the builder with this one.</summary>
    public static void ReplaceIn(IConfigurationBuilder configuration)
    {
        for (var i = 0; i < configuration.Sources.Count; i++)
        {
            if (configuration.Sources[i] is EnvironmentVariablesConfigurationSource source)
            {
                configuration.Sources[i] = new Source(source.Prefix);
            }
        }

        // Sources added to a ConfigurationManager are loaded when added; reload the replaced ones.
        (configuration as IConfigurationRoot)?.Reload();
    }

    private sealed class Source(string? prefix) : IConfigurationSource
    {
        public IConfigurationProvider Build(IConfigurationBuilder builder) =>
            new NonEmptyEnvironmentVariables(prefix);
    }
}

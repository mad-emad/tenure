using System.Reflection;

namespace Tenure.Api.Common.Hosting;

public static class BuildContext
{
    /// <summary>
    /// True while the SDK's build-time OpenAPI generation runs the application to read its
    /// endpoints (05-architecture.md API-65). Nothing that needs a database or configuration
    /// secrets may run then.
    /// </summary>
    public static bool IsGeneratingDocument { get; } =
        string.Equals(
            Assembly.GetEntryAssembly()?.GetName().Name,
            "GetDocument.Insider",
            StringComparison.Ordinal
        );
}

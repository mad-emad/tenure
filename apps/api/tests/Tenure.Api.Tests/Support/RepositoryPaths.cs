namespace Tenure.Api.Tests.Support;

/// <summary>Folders of the source tree, found from the test binaries' location.</summary>
public static class RepositoryPaths
{
    public static readonly string Root = FindRoot();

    public static string Api => Path.Combine(Root, "apps", "api", "src", "Tenure.Api");

    public static string Migrations => Path.Combine(Api, "Common", "Persistence", "Migrations");

    public static string Architecture =>
        Path.Combine(Root, "apps", "api", "tests", "Tenure.Api.Tests", "Architecture");

    private static string FindRoot()
    {
        for (
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            folder is not null;
            folder = folder.Parent
        )
        {
            if (File.Exists(Path.Combine(folder.FullName, "pnpm-workspace.yaml")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("The repository root was not found above the tests.");
    }
}

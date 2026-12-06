namespace Tenure.Api.Common.Hosting;

/// <summary>
/// The one writer to standard output and standard error: a console command's result goes here,
/// never through the logger (05-architecture.md API-02, 06-tooling.md TOOL-27).
/// </summary>
public static class ConsoleOutput
{
#pragma warning disable RS0030 // System.Console is banned everywhere else; this is the allow-listed writer (TOOL-27)
    public static void Line(string text) => Console.Out.WriteLine(text);

    public static void Error(string text) => Console.Error.WriteLine(text);
#pragma warning restore RS0030
}

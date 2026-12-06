namespace Tenure.Api.Tests.Support;

/// <summary>
/// Captures what a console command prints. The console is process-wide, so captures run one at a
/// time; lines written by anything else meanwhile are only extra text to skip.
/// </summary>
public static class ConsoleCapture
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public static async Task<(T Result, string Output)> RunAsync<T>(Func<Task<T>> work)
    {
        await Gate.WaitAsync(TestContext.Current.CancellationToken);
#pragma warning disable RS0030 // -- reading a command's own output is what this test helper is for
        var original = Console.Out;
        using var captured = new StringWriter();
        Console.SetOut(captured);
        try
        {
            var result = await work();
            return (result, captured.ToString());
        }
        finally
        {
            Console.SetOut(original);
#pragma warning restore RS0030
            Gate.Release();
        }
    }
}

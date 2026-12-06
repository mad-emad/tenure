namespace Tenure.Api.Common.Hosting;

public static class ConsoleCommandDispatcher
{
    public const int UnknownCommandExitCode = 2;

    /// <summary>
    /// A first argument that is not an option names a command. Options (<c>--key value</c>) are
    /// left to the web host, because the design-time tools start it with <c>--applicationName</c>.
    /// </summary>
    public static bool IsCommand(string[] args) =>
        args.Length > 0 && !args[0].StartsWith('-', StringComparison.Ordinal);

    public static async Task<int> RunAsync(string[] args)
    {
        var command = typeof(ConsoleCommandDispatcher)
            .Assembly.GetTypes()
            .Where(type =>
                type is { IsClass: true, IsAbstract: false }
                && typeof(IConsoleCommand).IsAssignableFrom(type)
            )
            .Select(type => (IConsoleCommand)Activator.CreateInstance(type)!) // public parameterless constructor
            .FirstOrDefault(candidate =>
                string.Equals(candidate.Name, args[0], StringComparison.Ordinal)
            );

        if (command is null)
        {
            ConsoleOutput.Error($"Unknown command '{args[0]}'.");
            return UnknownCommandExitCode;
        }

        return await command.RunAsync(args[1..], CancellationToken.None);
    }
}

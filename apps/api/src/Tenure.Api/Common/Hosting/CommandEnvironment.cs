namespace Tenure.Api.Common.Hosting;

/// <summary>The environment name a console command runs in (the <c>seed</c> command needs Development).</summary>
public sealed record CommandEnvironment(string Name)
{
    public bool IsDevelopment => string.Equals(Name, "Development", StringComparison.Ordinal);
}

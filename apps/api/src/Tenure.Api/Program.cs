using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Hosting;

// An argument that is not an option (`migrate`, `reset-link`, `seed`) runs a console command
// instead of the web server (05-architecture.md API-02).
if (ConsoleCommandDispatcher.IsCommand(args))
{
    return await ConsoleCommandDispatcher.RunAsync(args);
}

var builder = WebApplication.CreateBuilder(args);
builder.AddPlatformServices();

var app = builder.Build();
app.UsePlatformPipeline();
app.MapEndpointGroups();

await app.RunAsync();
return 0;

public partial class Program;

using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Exits.Requests;

namespace Tenure.Api.Features.Exits;

/// <summary>
/// The Exits module's services and route groups: the only place its routes are composed
/// (05-architecture.md API-05, API-56).
/// </summary>
public sealed class ExitsEndpoints : IEndpointGroup
{
    private const string Tag = "exits";

    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<WaitingSteps>();
        services.AddScoped<IWaitingSteps>(sp => sp.GetRequiredService<WaitingSteps>());
        services.AddScoped<IDailyTask, ExitsDailyTask>();
        services.AddScoped<IDemoSeed, ExitsDemoSeed>();
        services.AddScoped<IFileReadRule, ExitAttachmentFileReadRule>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var mine = app.MapApiGroup("me/exit", Tag);
        GetMyExit.Map(mine);
        FileResignation.Map(mine);

        var exits = app.MapApiGroup("exits", Tag);
        ListExits.Map(exits);
        GetExitCounts.Map(exits);
        FileTermination.Map(exits);
        GetExit.Map(exits);
        UpdateExit.Map(exits);
        WithdrawExit.Map(exits);
        ApproveExit.Map(exits);
        RejectExit.Map(exits);
        AddExitAttachment.Map(exits);
        DeleteExitAttachment.Map(exits);
    }
}

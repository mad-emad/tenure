using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Leave.Balances;
using Tenure.Api.Features.Leave.LeavePolicies;
using Tenure.Api.Features.Leave.Requests;

namespace Tenure.Api.Features.Leave;

public sealed class LeaveEndpoints : IEndpointGroup
{
    private const string Tag = "leave";

    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<LeaveRequestChecks>();
        services.AddScoped<LeaveWaitingSteps>();
        services.AddScoped<IWaitingSteps>(provider =>
            provider.GetRequiredService<LeaveWaitingSteps>()
        );
        services.AddScoped<IDailyTask, LeaveDailyTask>();
        services.AddScoped<IDemoSeed, LeaveDemoSeed>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var policies = app.MapApiGroup("leave-policies", Tag);
        ListLeavePolicies.Map(policies);
        ListLeavePolicyOptions.Map(policies);
        GetLeavePolicy.Map(policies);
        CreateLeavePolicy.Map(policies);
        UpdateLeavePolicy.Map(policies);
        DeleteLeavePolicy.Map(policies);

        var balances = app.MapApiGroup("leave-balances", Tag);
        GetLeaveBalances.Map(balances);
        AdjustLeaveBalance.Map(balances);
        GetMyLeaveBalances.Map(app.MapApiGroup("me/leave-balances", Tag));

        var mine = app.MapApiGroup("me/leave-requests", Tag);
        ListMyLeaveRequests.Map(mine);
        SubmitLeaveRequest.Map(mine);
        PreviewLeaveRequest.Map(mine);

        ListTeamLeaveRequests.Map(app.MapApiGroup("team/leave-requests", Tag));
        GetTeamLeaveCalendar.Map(app.MapApiGroup("team/leave-calendar", Tag));

        var requests = app.MapApiGroup("leave-requests", Tag);
        ListLeaveRequests.Map(requests);
        GetLeaveRequest.Map(requests);
        ApproveLeaveRequest.Map(requests);
        RejectLeaveRequest.Map(requests);
        CancelLeaveRequest.Map(requests);
    }
}

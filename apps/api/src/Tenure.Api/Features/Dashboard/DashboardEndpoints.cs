using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Features.Dashboard;

/// <summary>
/// Registers the Dashboard endpoints (05-architecture.md API-56): the Admin dashboard, the employee
/// home and the My team overview and approvals. Each reads other modules' entities only.
/// </summary>
public sealed class DashboardEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        GetDashboard.Map(app.MapApiGroup("dashboard", tag: "dashboard"));
        GetMyHome.Map(app.MapApiGroup("me/home", tag: "dashboard"));
        GetTeamOverview.Map(app.MapApiGroup("team/overview", tag: "dashboard"));
        ListTeamWaiting.Map(app.MapApiGroup("team/waiting", tag: "dashboard"));
    }
}

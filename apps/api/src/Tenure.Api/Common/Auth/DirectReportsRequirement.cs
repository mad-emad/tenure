using Microsoft.AspNetCore.Authorization;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// <c>HasDirectReports</c>: at least one person not Ended names the caller as reporting manager
/// (AUTHZ-03); one indexed existence query, run only where the policy is used.
/// </summary>
internal sealed class DirectReportsRequirement
    : AuthorizationHandler<DirectReportsRequirement>,
        IAuthorizationRequirement
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DirectReportsRequirement requirement
    )
    {
        if (context.Resource is not HttpContext http)
        {
            return;
        }

        var user = http.RequestServices.GetRequiredService<CurrentUser>();
        if (!user.IsSignedIn)
        {
            return;
        }

        var db = http.RequestServices.GetRequiredService<AppDbContext>();
        var today = http.RequestServices.GetRequiredService<OrgClock>().Today;
        if (await DirectReports.AnyAsync(db, user.EmployeeId, today, http.RequestAborted))
        {
            context.Succeed(requirement);
        }
    }
}

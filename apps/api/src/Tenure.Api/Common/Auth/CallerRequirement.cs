using Microsoft.AspNetCore.Authorization;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// A policy requirement on the caller's facts loaded by session validation (AUTHZ-03); none of
/// them costs a query.
/// </summary>
internal sealed class CallerRequirement(string policy, Func<CurrentUser, bool> test)
    : AuthorizationHandler<CallerRequirement>,
        IAuthorizationRequirement
{
    public string Policy { get; } = policy;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CallerRequirement requirement
    )
    {
        if (context.Resource is HttpContext http)
        {
            var user = http.RequestServices.GetRequiredService<CurrentUser>();
            if (user.IsSignedIn && requirement.Allows(user))
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }

    private bool Allows(CurrentUser user) => test(user);
}

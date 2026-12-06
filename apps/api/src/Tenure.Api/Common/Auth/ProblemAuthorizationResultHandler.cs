using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Demo;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// Answers a refused policy with ProblemDetails instead of a redirect (04-security.md AUTHZ-04):
/// 401 <c>common.unauthenticated</c>, or <c>demo.expired</c> when session validation refused an
/// ended demo (SEC-10); 403 <c>common.forbidden</c>, or <c>demo.only</c> when the
/// <c>DemoOrganization</c> policy failed (SEC-39).
/// </summary>
internal sealed class ProblemAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    public Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult
    )
    {
        if (authorizeResult.Succeeded)
        {
            return next(context);
        }

        if (
            authorizeResult.Challenged
            || !context.RequestServices.GetRequiredService<CurrentUser>().IsSignedIn
        )
        {
            var error = context.Items.ContainsKey(SessionValidation.DemoExpiredItem)
                ? DemoErrors.Expired
                : CommonErrors.Unauthenticated;
            return ProblemWriter.WriteAsync(context, error);
        }

        var demoOnly =
            authorizeResult
                .AuthorizationFailure?.FailedRequirements.OfType<CallerRequirement>()
                .Any(r =>
                    string.Equals(r.Policy, Policies.DemoOrganization, StringComparison.Ordinal)
                ) == true;
        return ProblemWriter.WriteAsync(
            context,
            demoOnly ? DemoErrors.Only : CommonErrors.Forbidden
        );
    }
}

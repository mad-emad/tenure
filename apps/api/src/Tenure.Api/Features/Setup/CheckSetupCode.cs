using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.RateLimiting;

namespace Tenure.Api.Features.Setup;

/// <summary>
/// <c>POST /api/v1/setup/code-check</c>: tells the setup page whether the code is right before it
/// shows the form; changes nothing (04-security.md SEC-34, 08-self-hosting.md HOST-53).
/// </summary>
public static class CheckSetupCode
{
    public sealed record Request
    {
        [Required, StringLength(SetupRules.CodeMaxLength)]
        public required string Code { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("code-check", Handle)
            .WithName(nameof(CheckSetupCode))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AllowAnonymous()
            .IgnoreSession()
            .RequireRateLimiting(RateLimits.Setup);

    internal static async Task<NoContent> Handle(
        Request request,
        SetupAvailability setup,
        SetupCode code,
        CancellationToken ct
    )
    {
        if (!await setup.IsOpenAsync(ct))
        {
            throw new DomainException(CommonErrors.NotFound);
        }

        return code.Matches(request.Code)
            ? TypedResults.NoContent()
            : throw new DomainException(SetupErrors.InvalidCode);
    }
}

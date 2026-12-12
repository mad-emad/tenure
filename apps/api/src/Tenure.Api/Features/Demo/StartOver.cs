using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// <c>POST /api/v1/demo/start-over</c> (09-demo.md DEMO-31, DEMO-64): the limits of a new start
/// first; only when all pass is the browser's current demo organization deleted and a new one
/// provisioned, in the same request. An ended demo cookie counts as no demo (SEC-10).
/// </summary>
public static class StartOver
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("start-over", Handle)
            .WithName(nameof(StartOver))
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .AllowAnonymous()
            .ToleratesEndedDemo()
            .WithMetadata(DemoBudget.Exempt);

    internal static Task<
        Results<Created<DemoStartResponse>, Ok<DemoStartResponse>, DemoRefusal>
    > Handle(
        StartDemo.Request request,
        [FromHeader(Name = StartDemo.IdempotencyHeader), StringLength(StartDemo.KeyMaxLength)]
            string? idempotencyKey,
        CurrentUser user,
        TenantContext tenant,
        DemoProvisioner provisioner,
        CancellationToken ct
    )
    {
        var key = StartDemo.KeyOf(idempotencyKey);
        // The organization comes from the session only, and only a live demo one is replaced.
        var current = user.IsSignedIn && user.IsDemoOrganization ? tenant.OrganizationId : null;
        return provisioner.StartAsync(key, request.TimeZone, current, ct);
    }
}

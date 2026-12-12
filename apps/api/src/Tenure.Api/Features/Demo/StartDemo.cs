using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// <c>POST /api/v1/demo</c> (09-demo.md §2.3, 04-security.md SEC-38): provisions a demo
/// organization in one request and one transaction and signs this browser in as its HR Admin.
/// The same <c>Idempotency-Key</c> again answers 200 with the same organization (DEMO-03).
/// </summary>
public static class StartDemo
{
    public const string IdempotencyHeader = "Idempotency-Key";

    /// <summary>The length of the stored start key; a UUID needs 36 of it.</summary>
    public const int KeyMaxLength = 64;

    public sealed record Request
    {
        /// <summary>The IANA zone the browser reports; an unknown one becomes UTC (DEMO-05).</summary>
        [StringLength(OrganizationRow.TimeZoneMaxLength)]
        public string? TimeZone
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(StartDemo))
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .AllowAnonymous()
            .ToleratesEndedDemo()
            .WithMetadata(DemoBudget.Exempt);

    internal static Task<
        Results<Created<DemoStartResponse>, Ok<DemoStartResponse>, DemoRefusal>
    > Handle(
        Request request,
        [FromHeader(Name = IdempotencyHeader), StringLength(KeyMaxLength)] string? idempotencyKey,
        DemoProvisioner provisioner,
        CancellationToken ct
    ) => provisioner.StartAsync(KeyOf(idempotencyKey), request.TimeZone, replacing: null, ct);

    /// <summary>A request without a valid UUID in the header answers 400 (DEMO-03).</summary>
    internal static Guid KeyOf(string? header) =>
        Guid.TryParse(header, out var key) && key != Guid.Empty
            ? key
            : throw new InvalidRequestException(
                IdempotencyHeader,
                "Send a random UUID in the Idempotency-Key header."
            );
}

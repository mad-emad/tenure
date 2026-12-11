using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits.Domain;

namespace Tenure.Api.Features.Exits.Requests;

/// <summary>
/// <c>GET /api/v1/exits/{id}</c>: Admins read any exit request; the employee reads only their own
/// resignation, never a termination about them (EXIT-30, EXIT-31).
/// </summary>
public static class GetExit
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetExit))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<ExitDetailResponse>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var exit = await db.Set<ExitRequest>()
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);

        var mayRead =
            access.IsAdmin || (exit.Kind == ExitKind.Resignation && access.IsSelf(exit.EmployeeId));
        if (!mayRead)
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var detail = await ExitDetailResponse.BuildAsync(db, access, exit, clock.Today, ct);
        return TypedResults.Ok(detail);
    }
}

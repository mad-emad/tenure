using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.People.Employees;

namespace Tenure.Api.Features.People.Profile;

/// <summary>
/// <c>GET /api/v1/me/profile</c>: the caller's own private profile, the same shape an Admin reads
/// (PPL-62).
/// </summary>
public static class GetMyProfile
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetMyProfile))
            .RequireAuthorization(Policies.SignedIn);

    internal static Task<Results<Ok<GetEmployeeProfile.Response>, NotFound>> Handle(
        AppDbContext db,
        Access access,
        CurrentUser user,
        OrgClock clock,
        PeopleGuards guards,
        CancellationToken ct
    ) => GetEmployeeProfile.Handle(user.EmployeeId, db, access, clock, guards, ct);
}
